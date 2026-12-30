namespace GhostCursor;

// Decode only local navigation and cancellation. The Electron side never
// sends a transcript, a path or a write request through this channel.
internal sealed record JobDirection(ParallelJob Job,string Action,WorkItem? Draft=null,Tool? Target=null)
{
  internal PendingTarget? Reservation=>Target==null?null:
    Job.Parked.SingleOrDefault(x=>x.Destination==Target && x.Current(Job.Plan));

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
    Tool? app=action switch
    {
      "target-word"=>Tool.Word,
      "target-excel"=>Tool.Excel,
      "target-slides"=>Tool.Slides,
      _=>null
    };
    if(app!=null)return new(selected,action,Target:app);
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
    if(request.Target is {} app)
    {
      if(request.Reservation is {} pending)OnParkedCommand(selected,pending,true);
      else
      {
        string name=app==Tool.Slides?"PowerPoint":app.ToString();
        WorkStatus("Kein "+name+"-Ziel vorgemerkt");
      }
    }
    else if(request.Action=="resume")
    {
      if(selected.Parked.Count==1)OnParkedCommand(selected,selected.Parked[0],true);
      else ChooseDestination(selected);
    }
  }

  private void ChooseDestination(ParallelJob job)
  {
    job.Status=job.Parked.Count==0?"Kein geparktes Ziel · Ziel erneut wählen":"Mehrere Ziele · Wähle die passende App";
    studio=true;
    ShowJob(job);
  }

  private void OnParkedCommand(ParallelJob job,PendingTarget target,bool resume)
  {
    if(!enabled || !studio || writing || saving || connecting || reviewingSlides ||
       work!=job.Plan || !jobs.Contains(job) || !job.Forget(target))return;
    if(!resume || !target.Current(job.Plan))
    {
      job.Status=resume?"Entwurf oder Frist geändert · Ziel erneut wählen":"Ziel verworfen · "+target.Label;
      ShowJob(job);
      return;
    }
    var id=placement.Reset();
    if(target is ParkedSlides slides && !placement.Restore(id,slides.Review))
    {
      job.Status="Ziel abgelaufen · Neu wählen";
      ShowJob(job);
      return;
    }
    reviewingSlides=true;
    KeepEditorActive(true);
    _=PresentTarget(id,job,target);
  }

  private async Task PresentTarget(long id,ParallelJob job,PendingTarget pending)
  {
    // Only a successfully captured replacement can supersede a parked
    // destination. An unrelated review or a failed capture leaves it alone.
    if(pending.Destination!=null && !job.ReplaceDestination(pending))
    {
      ReviewNotice("Entwurf oder Frist geändert · Ziel erneut wählen");
      return;
    }
    var token=job.Lifetime;
    async void Park()
    {
      if(writing || !placement.Active(id) || work!=job.Plan || !job.Park(pending))return;
      ClearReview();
      job.Status="Ziel geparkt · Frist läuft weiter";
      ShowJob(job);
      try
      {
        while(pending.Remaining>0)await Task.Delay(TimeSpan.FromMilliseconds(pending.Remaining),token);
      }
      catch(OperationCanceledException) { return; }
      if(!job.Forget(pending))return;
      job.Status="Ziel abgelaufen · "+pending.Label;
      if(job.Plan==work && studio && !reviewingSlides)WorkStatus(job.Status);
    }
    if(pending is ParkedTarget text)
    {
      void Accept(ForegroundPartner? beside)=>ApproveText(id,text.Handle,job.Plan,text.Item,text.Review,text.Edition,beside);
      parkReview=text.Review.MoveAway ? Park : null;
      card.ReviewText(text.Review,()=>Accept(null),()=>ReviewSlides(-1),parkReview,Accept);
    }
    else if(pending is ParkedSlides slides)
    {
      parkReview=Park;
      card.ReviewPlacement(slides.Review,()=>ApproveSlides(id,slides),()=>ReviewSlides(-1),Park,
        front=>ApproveSlides(id,slides,front));
    }
    else throw new InvalidOperationException();
    try { await Task.Delay(TimeSpan.FromMilliseconds(pending.Remaining),token); }
    catch(OperationCanceledException) { return; }
    if(placement.Active(id) && !writing)ReviewNotice("Vorschau abgelaufen · Ziel erneut wählen");
  }
}
