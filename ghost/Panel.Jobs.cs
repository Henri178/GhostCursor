namespace GhostCursor;

// Decode only local navigation and cancellation. The Electron side never
// sends a transcript, a path or a write request through this channel.
internal sealed record JobDirection(ParallelJob Job,string Action,WorkItem? Draft=null)
{
  internal static JobDirection? Resolve(IReadOnlyList<ParallelJob> jobs,ParallelJob active,string action)
  {
    if(action.Length is 0 or >24 || !jobs.Contains(active))return null;
    var selected=active;
    if(action is "next-job" or "previous-job")
    {
      if(jobs.Count<2)return null;
      int current=0;
      while(jobs[current]!=active)current++;
      int step=action=="next-job"?1:-1;
      return new(jobs[(current+step+jobs.Count)%jobs.Count],"show");
    }
    if(action=="resume")return new(active,action);
    if(action.StartsWith("job:",StringComparison.Ordinal))
    {
      var parts=action.Split(':');
      if(parts.Length is not (2 or 3) || parts[1].Length is 0 or >4 ||
        parts[1][0]=='0' || !parts[1].All(char.IsAsciiDigit) ||
        !int.TryParse(parts[1],out int number) ||
        jobs.FirstOrDefault(x=>x.Number==number) is not {} found)return null;
      selected=found;
      if(parts.Length==2)return new(selected,"show");
      action=parts[2];
    }
    if(action=="stop-search")return new(selected,action);
    var items=selected.Plan.Items;
    var draft=action=="sources"?items.LastOrDefault(x=>x.Name=="Fundstellen"):
      items.FirstOrDefault(x=>action switch
      {
        "mail"=>x.Kind==TaskKind.Reply,
        "report"=>x.Kind==TaskKind.Brief,
        "deck"=>x.Pages!=null,
        "tasks"=>x.Kind==TaskKind.Tasks,
        "table"=>x.Data!=null,
        "original"=>x.Data!=null || x.Name is "Original" or "Quellen",
        _=>false
      });
    return draft==null?null:new(selected,action,draft);
  }
}

internal sealed partial class Panel
{
  private Action? parkReview;

  // A local direction may navigate, cancel, or redisplay an existing draft.
  // It cannot create a source, start a search, approve, save or write.
  private void DirectJob(string action)
  {
    if(!enabled || writing || saving || connecting || work==null)return;
    if(action=="park"){ parkReview?.Invoke();return; }
    var request=JobDirection.Resolve(jobs,ActiveJob,action);
    if(request is { Action:"stop-search", Job:var searchJob })
    {
      bool running=searchJob.Search!=null;
      if(running)
      {
        searchJob.Cancel();
        searchJob.Status="Recherche gestoppt";
      }
      if(studio && !reviewingSlides)card.ParallelStatus("Auftrag "+searchJob.Number+
        (running?" · Recherche gestoppt":" · Keine laufende Recherche"));
      return;
    }
    if(reviewingSlides)return;
    if(request==null)
    {
      const string missing="Auftrag oder Ausgabe nicht verfügbar";
      if(studio)card.ParallelStatus(missing);
      else ReviewNotice(missing);
      return;
    }
    var selected=request.Job;
    if(request.Draft is {} draft)selected.Plan.Choose(draft);
    ++revision;
    DropProposal();
    displayed=null;pendingSheet=null;caption=null;
    studio=true;
    ShowJob(selected);
    if(request.Action=="resume")ResumeTarget(selected);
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
    var (handle,item,review,_,edition)=pending;
    void Accept(ForegroundPartner? beside)=>ApproveText(id,handle,job.Plan,item,review,edition,beside);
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
