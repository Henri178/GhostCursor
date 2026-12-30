using System.Runtime.InteropServices;
namespace GhostCursor;

internal sealed partial class Panel
{
  private readonly SlidePlacement placement=new();
  private bool reviewingSlides,placingSlides;
  private nint lastSlides;
  [DllImport("user32.dll",EntryPoint="GetWindowLongW")] private static extern int GetWindowStyle(nint window,int index);
  [DllImport("user32.dll",EntryPoint="SetWindowLongW")] private static extern int SetWindowStyle(nint window,int index,int style);
  private void KeepEditorActive(bool review)
  {
    if(self==0)return;
    const int noActivate=0x08000000;
    int style=GetWindowStyle(self,-20);
    if(((style&noActivate)!=0)!=review)SetWindowStyle(self,-20,review?style|noActivate:style&~noActivate);
  }

  // Allow the mouse to click a review button without activating this window
  // over the user's PowerPoint text field. Never synthesize input or refocus.
  private nint ReviewMouse(nint hwnd,int message,nint w,nint l,ref bool handled)
  {
    if(message==0x6 && studio && (w&0xffff)!=0 && l!=0 && l!=self)
      lastSlides=l; // WM_ACTIVATE identifies the window that handed us focus.
    if(message!=0x21)return 0;
    if(!reviewingSlides && !(studio && card.OverSlideReview))
    {
      if(studio)KeepEditorActive(false);
      return 0;
    }
    handled=true;
    return 3; // WM_MOUSEACTIVATE / MA_NOACTIVATE
  }

  private void ClearReview()
  {
    placement.Reset();
    reviewingSlides=false;
    parkReview=null;
    card.ClearSideWrite();
    KeepEditorActive(false);
  }
  private void ReviewNotice(string message)
  {
    ClearReview();
    studio=false;
    ++revision;
    caption=null;
    notice=Environment.TickCount64+4200;
    Status(message);
  }

  // A local direction may open a review or invalidate one. Commit is reachable
  // only via the button bound to that particular review object.
  private async void ReviewSlides(int position)
  {
    if(position==-1)
    {
      if(placingSlides)
      {
        placement.Reset();
        card.OfficeProgress(stopping:true);
      }
      else if(reviewingSlides)ReviewNotice("Einfügen abgebrochen · Entwürfe bleiben");
      else if(enabled && !saving && !writing && work!=null && ActiveJob.Parked.Count!=0)
      {
        ActiveJob.Prune();
        if(ActiveJob.Parked.Count!=1)
        {
          ChooseDestination(ActiveJob);
          return;
        }
        ActiveJob.Forget(ActiveJob.Parked[0]);
        ActiveJob.Status="Ziel verworfen";
        if(studio)ShowJob(ActiveJob);
        else ReviewNotice("Ziel verworfen · Entwürfe bleiben");
      }
      return;
    }
    if(!enabled || writing || saving || connecting || position is <0 or >9999)return;
    if(work is not {} plan)
    {
      if(!studio)ReviewNotice("Zuerst eine Auswahl mit Parallel festhalten");
      return;
    }
    nint handle=OfficeWindow.GetForegroundWindow();
    if(handle==self)handle=lastSlides;
    parkReview=null;
    card.ClearSideWrite();
    var id=placement.Reset();
    reviewingSlides=true;
    KeepEditorActive(true);
    studio=true;
    ++revision;
    DropProposal();
    displayed=null;pendingSheet=null;caption=null;
    try
    {
      var item=SlideReview.Source(plan);
      long edition=plan.Edition(item);
      var draft=SlideReview.Prepare(plan);
      var anchor=await worker.InvokeAsync(()=>
      {
        if(handle==0 || !placement.Active(id) || OfficeWindow.Inspect(handle) is not { App:"POWERPNT" } ppt)
          throw new InvalidOperationException();
        return SlideAnchor.Capture(ppt,position);
      });
      if(!placement.Active(id) || plan!=work || !enabled)return;
      if(!InPresentation(handle) || plan.Edition(item)!=edition)throw new InvalidOperationException();
      lastSlides=handle;
      var review=placement.Show(id,anchor,draft,plan.Input.Style);
      if(review==null)return;
      await PresentTarget(id,ActiveJob,new ParkedSlides(item,review,plan,edition));
    }
    catch(OperationCanceledException) { }
    catch
    {
      if(placement.Active(id) && enabled)ReviewNotice("Folien, Beitrag und PowerPoint-Ziel prüfen");
    }
  }
  private bool InPresentation(nint handle)
  {
    var current=OfficeWindow.GetForegroundWindow();
    return current==handle || current==self && lastSlides==handle;
  }
  private async void ApproveSlides(long id,ParkedSlides pending,ForegroundPartner? beside=null)
  {
    if(!enabled || writing || !reviewingSlides || !placement.Active(id) || work!=pending.Owner)return;
    var review=pending.Review;
    if(!pending.Current(pending.Owner) || !placement.Claim(id,review))
    {
      ReviewNotice("Entwurf oder Frist geändert · Erneut prüfen");
      return;
    }
    writing=placingSlides=true;
    string outcome;
    try
    {
      using var focus=beside==null?null:new ForegroundWatch(beside);
      card.OfficeProgress();
      bool confirmed=await worker.InvokeAsync(()=>
      {
        if(beside==null)placement.Insert(id,review,()=>InPresentation(review.Anchor.After.Window.Handle));
        else if(!placement.InsertBeside(id,review,beside,()=>placement.Active(id) && focus!.Steady))return false;
        RememberOutput(pending.Owner,pending.Item);
        return true;
      });
      int count=review.Draft.Pages!.Length;
      outcome=confirmed && focus?.Steady!=false?$"{count} {(count==1?"Folie":"Folien")} nach Folie {review.Anchor.After.Index} eingefügt":
        "Fenster gewechselt · Präsentation prüfen";
    }
    catch { outcome="Einfügen gestoppt · Präsentation prüfen"; }
    if(!placement.Active(id))outcome="Stopp angefordert · Präsentation prüfen · Entwürfe bleiben";
    if(FinishWrite())ReviewNotice(outcome);
  }
}
