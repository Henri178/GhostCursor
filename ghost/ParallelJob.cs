namespace GhostCursor;

internal sealed class ParallelJob(int number,ParallelPlan plan,Dictionary<WorkItem,byte[]> files)
{
  internal int Number=>number;
  internal ParallelPlan Plan=>plan;
  internal Dictionary<WorkItem,byte[]> Files=>files;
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
    WorkStatus("Europe PMC wird durchsucht …");
    try
    {
      var result=await Literature.Search(job.Query.Trim(),cancel.Token);
      if(job.Search!=cancel)return;
      job.Plan.AddSources(result);
      job.Status="Fundstellen bereit";
    }
    catch(ArgumentException) { job.Status="Ein bis sechs Suchwörter eingeben"; }
    catch(Exception) when(cancel.IsCancellationRequested) { return; }
    catch { job.Status="Keine passenden Belege oder Dienst nicht erreichbar"; }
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
