namespace GhostCursor;

internal sealed partial class Panel
{
  private ITextTarget CaptureText(nint handle,Tool? expected,TaskKind kind)
  {
    var window=OfficeWindow.Inspect(handle);
    if(Foreground.Inspect(handle,window,host) is not {} surface ||
       expected!=null && surface.Tool!=expected)throw new InvalidOperationException();
    return surface.Tool switch
    {
      Tool.Word or Tool.Excel when window!=null=>OfficeText.Capture(window),
      Tool.Browser when fields && FieldTarget.Inspect(surface) is {} field=>new BrowserText(field),
      Tool.Mail when kind==TaskKind.Reply && Outlook.IsClassic(surface)=>new MailDraft(surface),
      _=>throw new InvalidOperationException()
    };
  }

  private async void ReviewText(Tool? expected=null)
  {
    if(!enabled || writing || saving || connecting)return;
    if(work is not {} plan)
    {
      if(!studio)ReviewNotice("Zuerst eine Auswahl mit Parallel festhalten");
      return;
    }
    nint handle=OfficeWindow.GetForegroundWindow();
    if(handle==self)handle=lastSlides;
    parkReview=null;
    card.ClearSideWrite();
    ActiveJob.Parked=null;
    var id=placement.Reset();
    reviewingSlides=studio=true;
    KeepEditorActive(true);
    ++revision;
    DropProposal();
    displayed=null;pendingSheet=null;caption=null;
    card.Idle("Einfügestelle wird geprüft …");
    try
    {
      var item=plan.Current;
      if(expected==Tool.Word && plan.Input.Data!=null && item.Kind!=TaskKind.Brief)
        item=plan.Items.Single(x=>x.Kind==TaskKind.Brief);
      var edition=plan.Edition(item);
      string body=plan.Output(item).Body+(string.IsNullOrWhiteSpace(plan.Note)?"":"\n\n"+plan.Note);
      if(!Drafts.Allowed(body) || string.IsNullOrWhiteSpace(body))throw new InvalidOperationException();
      var review=await worker.InvokeAsync(()=>
      {
        if(!placement.Active(id) || !InPresentation(handle))throw new InvalidOperationException();
        var target=CaptureText(handle,expected,item.Kind);
        return new TextReview(target,body,Environment.TickCount64+120000);
      });
      if(!placement.Active(id) || plan!=work || !enabled)return;
      if(!InPresentation(handle) || plan.Edition(item)!=edition)throw new InvalidOperationException();
      lastSlides=handle;
      await PresentText(id,ActiveJob,new(handle,item,review,plan,edition));
    }
    catch(OperationCanceledException) { }
    catch
    {
      if(placement.Active(id) && enabled)ReviewNotice("Text und Ziel prüfen · Leeren Absatz oder freie Zelle wählen");
    }
  }

  private async void ReviewFile(ParallelPlan plan,WorkItem item,long edition,ITextTarget target)
  {
    var id=placement.Reset();
    string body=plan.Output(item).Body+(string.IsNullOrWhiteSpace(plan.Note)?"":"\n\n"+plan.Note);
    if(!Drafts.Allowed(body)){ WorkStatus("Text prüfen oder kürzen");return; }
    reviewingSlides=true;
    var review=new TextReview(target,body,Environment.TickCount64+120000);
    card.ReviewText(review,()=>ApproveText(id,0,plan,item,review,edition),()=>ReviewSlides(-1));
    try { await Task.Delay(TimeSpan.FromMinutes(2),preparation!.Token); }
    catch(OperationCanceledException) { return; }
    if(placement.Active(id) && !writing)ReviewNotice("Vorschau abgelaufen · Neu speichern");
  }

  private async void ApproveText(long id,nint handle,ParallelPlan plan,WorkItem item,TextReview review,long edition,ForegroundPartner? beside=null)
  {
    if(!enabled || writing || work!=plan || !placement.Active(id))return;
    if(plan.Edition(item)!=edition || !review.Claim())
    {
      ReviewNotice("Text oder Frist geändert · Erneut prüfen");
      return;
    }
    writing=placingSlides=true;
    string outcome;
    try
    {
      bool confirmed=await worker.InvokeAsync(()=>
      {
        if(beside==null)review.Commit(()=>placement.Active(id) && (handle==0 || InPresentation(handle)));
        else if(!review.CommitBeside(beside,()=>placement.Active(id)))return false;
        if(handle==0 || OfficeWindow.Inspect(handle)?.App is "WINWORD" or "EXCEL")
          RememberOutput(plan,item);
        return true;
      });
      outcome=confirmed?"Übernommen · "+review.Label:"Fenster gewechselt · Einfügung im Ziel prüfen";
    }
    catch { outcome="Nicht bestätigt · Ziel vor erneutem Versuch prüfen"; }
    finally { writing=placingSlides=false; }
    if(enabled)ReviewNotice(outcome);
    else card.Close();
  }
}
