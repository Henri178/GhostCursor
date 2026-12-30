namespace GhostCursor;

internal sealed partial class Panel
{
  private ITextTarget CaptureText(nint handle,Tool? expected,WorkItem item,bool hasNote,Func<bool> current)
  {
    var window=OfficeWindow.Inspect(handle);
    if(Foreground.Inspect(handle,window,host) is not {} surface ||
       expected!=null && surface.Tool!=expected)throw new InvalidOperationException();
    return surface.Tool switch
    {
      Tool.Excel when window!=null && item.Data is {} grid=>hasNote
        ? throw new InvalidOperationException() : OfficeText.Capture(window,ExcelTable.Prepare(grid),current),
      Tool.Word or Tool.Excel when window!=null=>OfficeText.Capture(window,current:current),
      Tool.Browser when fields && FieldTarget.Inspect(surface) is {} field=>new BrowserText(field),
      Tool.Mail when item.Kind==TaskKind.Reply && Outlook.IsClassic(surface)=>new MailDraft(surface),
      _=>throw new InvalidOperationException()
    };
  }

  private async void ReviewText(Tool? expected=null,bool tableOnly=false)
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
    var id=placement.Reset();
    reviewingSlides=studio=true;
    KeepEditorActive(true);
    ++revision;
    DropProposal();
    displayed=null;pendingSheet=null;caption=null;
    card.Idle("Einfügestelle wird geprüft …");
    string issue="Text und Ziel prüfen · Leeren Absatz oder freie Zelle wählen";
    try
    {
      var item=tableOnly?plan.Items.SingleOrDefault(x=>x.Data!=null):plan.TextFor(expected);
      if(item==null)
      {
        ReviewNotice("In diesem Auftrag fehlt eine Zahlentabelle");
        return;
      }
      var edition=plan.Edition(item);
      bool hasNote=!string.IsNullOrWhiteSpace(plan.Note);
      if(item.Data is {} data)
        issue=hasNote?"Für Excel den Beitrag separat übernehmen oder löschen":
          $"Excel · {data.Count+1} × {data.Series+1} freie Zellen wählen und Beschriftungen prüfen";
      string body=plan.Output(item).Body+(hasNote?"\n\n"+plan.Note:"");
      if(!Drafts.Allowed(body) || string.IsNullOrWhiteSpace(body))throw new InvalidOperationException();
      var review=await worker.InvokeAsync(()=>
      {
        bool Current()=>placement.Active(id) && InPresentation(handle);
        if(!Current())throw new InvalidOperationException();
        var target=CaptureText(handle,expected,item,hasNote,Current);
        string preview=target is OfficeText { Table:{} table } ? table.Body : body;
        return new TextReview(target,preview,Environment.TickCount64+120000);
      });
      if(!placement.Active(id) || plan!=work || !enabled)return;
      if(!InPresentation(handle) || plan.Edition(item)!=edition)throw new InvalidOperationException();
      lastSlides=handle;
      await PresentTarget(id,ActiveJob,new ParkedTarget(handle,item,review,plan,edition));
    }
    catch(OperationCanceledException) { }
    catch
    {
      if(placement.Active(id) && enabled)ReviewNotice(issue);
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
      using var focus=beside==null?null:new ForegroundWatch(beside);
      var state=new OfficeWriteState(placement,id,focus);
      if(review.Destination!=null)card.OfficeProgress();
      bool confirmed=await worker.InvokeAsync(()=>
      {
        if(beside==null)review.Commit(()=>state.Active && (handle==0 || InPresentation(handle)),state);
        else if(!review.CommitBeside(beside,()=>state.Active,state))return false;
        if(handle==0 || OfficeWindow.Inspect(handle)?.App is "WINWORD" or "EXCEL")
          RememberOutput(plan,item);
        return true;
      });
      outcome=confirmed && focus?.Steady!=false?"Übernommen · "+review.Label:"Fenster gewechselt · Einfügung im Ziel prüfen";
    }
    catch { outcome="Nicht bestätigt · Ziel vor erneutem Versuch prüfen"; }
    if(!placement.Active(id))outcome="Stopp angefordert · Ziel prüfen · Entwürfe bleiben";
    if(FinishWrite())ReviewNotice(outcome);
  }
}
