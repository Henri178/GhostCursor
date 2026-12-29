namespace GhostCursor;

internal abstract record PendingTarget(WorkItem Item,ParallelPlan Owner,long Edition)
{
  internal abstract string Label { get; }
  internal abstract long Remaining { get; }
  internal bool Current(ParallelPlan plan)=>ReferenceEquals(plan,Owner) && Remaining>0 && plan.Edition(Item)==Edition;
}

internal sealed record ParkedTarget(nint Handle,WorkItem Item,TextReview Review,ParallelPlan Owner,long Edition)
  : PendingTarget(Item,Owner,Edition)
{
  internal override string Label=>Review.Label;
  internal override long Remaining=>Review.Remaining;
}

internal sealed record ParkedSlides(WorkItem Item,SlideReview Review,ParallelPlan Owner,long Edition)
  : PendingTarget(Item,Owner,Edition)
{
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
  internal PendingTarget? Parked;
  internal void Discard()
  {
    Cancel();
    Parked=null;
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
