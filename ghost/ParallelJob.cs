namespace GhostCursor;

internal abstract record PendingTarget(WorkItem Item,ParallelPlan Owner,long Edition)
{
  internal abstract Tool? Destination { get; }
  internal abstract string Label { get; }
  internal abstract long Remaining { get; }
  internal bool Current(ParallelPlan plan)=>ReferenceEquals(plan,Owner) && Remaining>0 && plan.Edition(Item)==Edition;
}

internal sealed record ParkedTarget(nint Handle,WorkItem Item,TextReview Review,ParallelPlan Owner,long Edition)
  : PendingTarget(Item,Owner,Edition)
{
  internal override Tool? Destination=>Review.Destination switch
  {
    { App:"WINWORD" } w when w.Handle==Handle=>Tool.Word,
    { App:"EXCEL" } w when w.Handle==Handle=>Tool.Excel,
    _=>null
  };
  internal override string Label=>Review.Label;
  internal override long Remaining=>Review.Pending ? Review.Remaining : 0;
}

internal sealed record ParkedSlides(WorkItem Item,SlideReview Review,ParallelPlan Owner,long Edition)
  : PendingTarget(Item,Owner,Edition)
{
  internal override Tool? Destination=>Tool.Slides;
  internal override string Label=>"PowerPoint · "+System.IO.Path.GetFileName(Review.Anchor.After.Document)+
    " · nach Folie "+Review.Anchor.After.Index;
  internal override long Remaining=>Review.Pending ? Math.Max(0,Review.Until-Environment.TickCount64) : 0;
}

internal sealed class ParallelJob(int number,ParallelPlan plan,Dictionary<WorkItem,byte[]> files)
{
  internal int Number=>number;
  internal ParallelPlan Plan=>plan;
  internal Dictionary<WorkItem,byte[]> Files=>files;
  private readonly CancellationTokenSource lifetime=new();
  internal CancellationToken Lifetime=>lifetime.Token;
  // One unapproved destination per Office application, owned by this job.
  // Timers and delayed button callbacks must match the exact reservation.
  private readonly List<PendingTarget> parked=[];
  internal IReadOnlyList<PendingTarget> Parked=>parked;
  internal bool Prune()=>parked.RemoveAll(x=>!x.Current(plan))!=0;
  internal bool Forget(PendingTarget target)=>parked.RemoveAll(x=>ReferenceEquals(x,target))!=0;
  internal bool ReplaceDestination(PendingTarget pending)
  {
    if(lifetime.IsCancellationRequested || pending.Destination is not (Tool.Word or Tool.Excel or Tool.Slides) ||
       !pending.Current(plan))return false;
    parked.RemoveAll(x=>x.Destination==pending.Destination);
    return true;
  }
  internal bool Park(PendingTarget pending)
  {
    if(!ReplaceDestination(pending))return false;
    parked.Add(pending);
    return true;
  }
  internal void Discard()
  {
    Cancel();
    parked.Clear();
    lifetime.Cancel();
    lifetime.Dispose();
  }
  internal string Query="";
  internal string Status="Lokal vorbereitet";
  internal CancellationTokenSource? Search;
  internal void Cancel()
  {
    Search?.Cancel();
    Search=null;
  }
}

internal sealed partial class Panel
{
  private async void Search(ParallelJob job)
  {
    if(job.Search!=null)
    {
      job.Cancel();
      WorkStatus("Recherche gestoppt");
      return;
    }
    if(job.Plan.Items.Count(x=>x.Name=="Fundstellen")>=3)
    {
      WorkStatus("Drei Recherchen vorhanden · Neuen Auftrag anlegen");
      return;
    }
    using var cancel=new CancellationTokenSource();
    job.Search=cancel;
    WorkStatus("Suche und Abgleich mit PubMed …");
    try
    {
      var result=await Literature.Search(job.Query.Trim(),cancel.Token);
      if(job.Search!=cancel)return;
      job.Plan.AddSources(result);
      job.Status="Fundstellen bereit";
    }
    catch(Exception) when(cancel.IsCancellationRequested || job.Search!=cancel) { return; }
    catch(ArgumentException) { job.Status="Ein bis sechs Suchwörter eingeben"; }
    catch(LiteratureIssue error) { job.Status=error.Message; }
    catch { job.Status="Recherche fehlgeschlagen · Erneut versuchen"; }
    finally
    {
      if(job.Search==cancel)
      {
        job.Search=null;
        if(job.Plan==work && studio && !reviewingSlides)WorkStatus(job.Status);
      }
    }
  }
}
