namespace GhostCursor;

internal sealed partial class Panel
{
  private Action? parkReview;

  // A local direction may navigate, cancel, or redisplay an existing draft.
  // It cannot create a source, start a search, approve, save or write.
  private void DirectJob(string action)
  {
    if(!enabled || writing || saving || connecting || work==null)return;
    if(action=="park"){ parkReview?.Invoke();return; }
    var selected=ActiveJob;
    if(action=="stop-search")
    {
      if(selected.Search!=null)
      {
        selected.Cancel();
        WorkStatus("Recherche gestoppt");
      }
      return;
    }
    if(reviewingSlides)return;
    if(action.StartsWith("job:",StringComparison.Ordinal) && action.Length is >=5 and <=8 &&
       action[4..].All(char.IsAsciiDigit) && int.TryParse(action[4..],out int number))
    {
      if(jobs.Find(x=>x.Number==number) is not {} found)
      {
        if(studio)WorkStatus("Auftrag nicht mehr verfügbar");
        else ReviewNotice("Auftrag nicht mehr verfügbar");
        return;
      }
      selected=found;
    }
    else if(action!="resume")
    {
      var draft=selected.Plan.Items.FirstOrDefault(x=>action switch
      {
        "mail"=>x.Kind==TaskKind.Reply,
        "report"=>x.Kind==TaskKind.Brief,
        "deck"=>x.Pages!=null,
        _=>false
      });
      if(draft==null)return;
      selected.Plan.Choose(draft);
    }
    ++revision;
    DropProposal();
    displayed=null;pendingSheet=null;caption=null;
    studio=true;
    ShowJob(selected);
    if(action=="resume")ResumeTarget(selected);
  }

  private void ResumeTarget(ParallelJob job)
  {
    var target=job.Parked;
    job.Parked=null;
    if(target==null || !target.Current(job.Plan))
    {
      job.Status="Text oder Frist geändert · Ziel erneut wählen";
      ShowJob(job);
      return;
    }
    reviewingSlides=true;
    KeepEditorActive(true);
    _=PresentText(placement.Reset(),job,target);
  }

  private async Task PresentText(long id,ParallelJob job,ParkedTarget pending)
  {
    var (handle,item,review,_,_)=pending;
    void Accept(OfficeWindow? beside)=>ApproveText(id,handle,job.Plan,item,review,beside);
    var token=job.Lifetime;
    async void Park()
    {
      if(writing || !placement.Active(id) || work!=job.Plan || !pending.Current(job.Plan))return;
      ClearReview();
      job.Parked=pending;
      job.Status="Ziel geparkt · Frist läuft weiter";
      ShowJob(job);
      try { await Task.Delay(TimeSpan.FromMilliseconds(review.Remaining),token); }
      catch(OperationCanceledException) { return; }
      if(!ReferenceEquals(job.Parked,pending))return;
      job.Parked=null;
      job.Status="Ziel abgelaufen · Neu wählen";
      if(job.Plan==work && studio && !reviewingSlides)WorkStatus(job.Status);
    }
    parkReview=review.MoveAway ? Park : null;
    card.ReviewText(review,()=>Accept(null),()=>ReviewSlides(-1),parkReview,Accept);
    try { await Task.Delay(TimeSpan.FromMilliseconds(review.Remaining),token); }
    catch(OperationCanceledException) { return; }
    if(placement.Active(id) && !writing)ReviewNotice("Vorschau abgelaufen · Ziel erneut wählen");
  }
}
