using Microsoft.Win32;
using System.IO;
using System.Text.Json;

namespace GhostCursor;

internal sealed partial class Panel
{
  private CancellationTokenSource? preparation;
  private ParallelPlan? work;
  private readonly List<ParallelJob> jobs=[];
  private int nextJob;
  private ParallelJob ActiveJob=>jobs.Single(x=>x.Plan==work);
  private Dictionary<WorkItem,byte[]> preparedFiles=>ActiveJob.Files;
  private void RememberOutput(ParallelPlan plan,WorkItem item)
  {
    if(plan.Items.Contains(item) && item.Name!="Fundstellen")
      profile.Learn([plan.Input.Sources[0].App,Tool.ParallelOutput],item.Kind,true,plan.Input.OutputTopic);
  }
  private void ShowJob(ParallelJob job)
  {
    if(job.Parked is {} target && !target.Current(job.Plan))job.Parked=null;
    notice=0;
    var active=OfficeWindow.GetForegroundWindow();
    KeepEditorActive(active!=self && OfficeWindow.Class(active) is "PPTFrameClass" or "XLMAIN" or "OpusApp");
    work=job.Plan;
    workHint=job.Status;
    confirmUntil=0;
    UpdateBadge();
    card.Studio(work,workHint,jobs);
  }
  private bool studio, saving;
  private int parallelId;
  private Source? pendingSheet;
  private Tool? recentApp;
  private string workHint="";
  private long confirmUntil;
  private void ResetWork()
  {
    ClearReview();
    lastSlides=0;
    preparation?.Cancel();
    preparation?.Dispose();
    preparation=null;
    if(jobs.Any(x=>x.Plan.Waiting!=null)) Send(new {kind="cancel",parallel=true,version});
    ++parallelId;
    work=null;
    pendingSheet=null;recentApp=null;
    foreach(var job in jobs)job.Discard();
    jobs.Clear();
    studio=false;
    confirmUntil=0;
    card.Badge(null);
  }
  private void WorkStatus(string text)
  {
    workHint=text;
    if(work!=null)ActiveJob.Status=text;
    if(studio && !reviewingSlides) card.ParallelStatus(text);
  }
  private string WorkSummary() => work?.Waiting!=null?"KI arbeitet im Hintergrund …":
    work?.Variant!=null?"KI-Entwurf bereit":"Lokal vorbereitet";
  private void UpdateBadge() => card.Badge(work?.Waiting!=null?"KI arbeitet":work?.Variant!=null?"KI bereit":"Parallel · "+work?.Current.Name);
  private async void OpenWork(bool add=false)
  {
    if(!enabled || writing || saving || studio || preparation!=null && work==null) return;
    var plan=proposal;
    var item=choice;
    var office=displayed;
    var sheet=pendingSheet;
    if(add && jobs.Count>=4)
    {
      WorkStatus("Vier Aufträge offen · Zuerst einen löschen");
      add=false;
    }
    if((add || work==null) && (plan==null || item==null) && office==null && sheet==null) return;
    studio=true;
    long rev=++revision;
    DropProposal();
    displayed=null;caption=null;pendingSheet=null;
    if(work!=null && !add)
    {
      if(plan!=null) work.Follow(plan.Target.Tool);
      else if(office!=null) work.Follow(office.To.Word?Tool.Word:Tool.Slides);
      ShowJob(ActiveJob);
      return;
    }
    preparation??=new();
    var token=preparation.Token;
    card.Idle("Entwürfe werden lokal vorbereitet …");
    try
    {
      var input=await worker.InvokeAsync(() =>
      {
        if(token.IsCancellationRequested) return null;
        var copy=plan!=null && item!=null ? flow.Pin(plan,item) :
          office!=null ? session.Pin(office) : sheet!=null ? session.PinSheet(sheet) : null;
        // The studio doesn't need the live destination or the old selection.
        // Don't resurrect a pinned reply after the user deletes its copy.
        if(copy!=null) { flow.Clear(); session.Clear(); }
        return copy;
      });
      if(input==null) throw new InvalidOperationException();
      var preferred=await worker.InvokeAsync(()=>profile.PreferredOutput(input.Sources[0].App,input.OutputTopic));
      int number=++nextJob;
      var batch=await Task.Run(()=>
      {
        var result=ParallelPlan.Prepare(input,token);
        if(preferred!=null && result.Items.FirstOrDefault(x=>x.Kind==preferred) is {} pick)result.Choose(pick);
        var files=new System.Collections.Concurrent.ConcurrentDictionary<WorkItem,byte[]>();
        Parallel.ForEach(result.Items,new ParallelOptions { CancellationToken=token,MaxDegreeOfParallelism=3 },
          draft=>files[draft]=ParallelDocuments.Build(draft,input.Style,""));
        return new ParallelJob(number,result,new(files));
      },token);
      if(token.IsCancellationRequested || rev!=revision || !enabled) return;
      jobs.Add(batch);
      ShowJob(batch);
    }
    catch(Exception) when(!token.IsCancellationRequested)
    {
      if(rev!=revision)return;
      if(work==null)ResetWork();
      else BackToLive();
      notice=Environment.TickCount64+2500;
      Status("Bitte die Auswahl erneut markieren");
    }
    catch(Exception) when(token.IsCancellationRequested) { }
  }
  private void BackToLive()
  {
    ClearReview();
    ++revision;studio=false;confirmUntil=0;
    if(work!=null) UpdateBadge();
    caption=null;
    Status(work==null?"Bereit · Auswahl markieren":"Parallel bereit · Weiterarbeiten");
  }
  private void ReceiveWork(JsonElement message,string? kind)
  {
    if(!enabled || work==null || kind is not ("failed" or "result")) return;
    var id=message.GetProperty("id").GetInt32();
    string? text=kind=="result"?message.GetProperty("text").GetString():null;
    var job=jobs.FirstOrDefault(x=>x.Plan.Resolve(id,text));
    if(job==null)return;
    if(job.Plan!=work)
    {
      job.Status=job.Plan.Variant==null?"KI nicht verfügbar":"KI-Entwurf bereit";
      return;
    }
    UpdateBadge();
    WorkStatus(work.Variant!=null?"KI-Entwurf bereit · Dein Text bleibt erhalten":"KI nicht verfügbar · Erneut versuchen");
  }
  private async void WorkCommand(string action)
  {
    if(!studio || work is not {} plan || !enabled || saving || writing || reviewingSlides) return;
    if(action!="forget")confirmUntil=0;
    switch(action)
    {
      case "resume": ResumeTarget(ActiveJob);return;
      case "unpark": ActiveJob.Parked=null;ActiveJob.Status="Ziel verworfen";ShowJob(ActiveJob);return;
      case "search": Search(ActiveJob);return;
      case "back": BackToLive();return;
      case "text": ReviewText();return;
      case "review": ReviewSlides(0);return;
      case "forget":
        if(confirmUntil<=Environment.TickCount64)
        {
          confirmUntil=Environment.TickCount64+5000;
          WorkStatus("Zum Löschen erneut klicken");
          return;
        }
        if(jobs.Count==1) { ResetWork();BackToLive();return; }
        if(plan.Waiting!=null)Send(new {kind="cancel",parallel=true,version});
        ActiveJob.Discard();
        jobs.Remove(ActiveJob);
        ShowJob(jobs[^1]);return;
      case "cancel":
        if(plan.Resolve(parallelId,null))
        {
          Send(new {kind="cancel",version,parallel=true});
          UpdateBadge();WorkStatus("KI gestoppt · Lokale Entwürfe bleiben");
        }
        return;
      case "ask":
        if(!plan.CanAsk || !card.CanUseModel || channel==null) return;
        if(jobs.Any(x=>x.Plan.Waiting!=null)) { WorkStatus("Eine KI-Anfrage läuft bereits");return; }
        var style=useStyle?new {look=plan.Input.Style.Look.ToString(),points=plan.Input.Style.Points,formal=plan.Input.Style.Formal}:null;
        var id=plan.Begin(++parallelId);
        Send(new {kind="draft",parallel=true,version,id,task=plan.Current.ModelTask.ToString(),
          text=plan.Input.Sources[0].Text,style});
        WorkStatus(WorkSummary());UpdateBadge();
        try { await Task.Delay(TimeSpan.FromSeconds(48),preparation!.Token); }
        catch(OperationCanceledException) { return; }
        if(jobs.Any(x=>x.Plan==plan) && plan.Resolve(id,null))
        {
          Send(new {kind="cancel",parallel=true,version});
          if(work==plan){ UpdateBadge();WorkStatus("Zeit abgelaufen · Noch einmal versuchen"); }
        }
        return;
      case "variant":
        if(plan.Variant!=null) plan.Choose(plan.Variant);
        goto case "show";
      case "show":
        ShowJob(ActiveJob);return;
      case "save":
        saving=true;
        var source=plan.Current;
        var edition=plan.Edition(source);
        var item=plan.ForExport;
        if(string.IsNullOrWhiteSpace(item.Body)) { saving=false; WorkStatus("Bitte zuerst Text ergänzen");return; }
        var note=plan.Note;
        try
        {
          string ext=item.Extension;
          var dialog=new SaveFileDialog {AddExtension=false,OverwritePrompt=false,
            Filter=ext==".pptx"?"PowerPoint (*.pptx)|*.pptx":"Word (*.docx)|*.docx|Editor (*.txt)|*.txt"+
              (item.Kind==TaskKind.Reply?"|Mailentwurf (*.eml)|*.eml":""),
            Title="Als neue Datei speichern",FileName="GhostCursor - "+item.Name};
          if(dialog.ShowDialog(card)!=true || plan!=work || !enabled ||
             plan.Current!=source || plan.Edition(source)!=edition) return;
          string destination=dialog.FileName;
          if(string.IsNullOrEmpty(Path.GetExtension(destination)))
            destination+=dialog.FilterIndex switch { 2=>".txt",3=>".eml",_=>ext };
          if(item.Kind==TaskKind.Reply && dialog.FilterIndex==3)
          {
            ReviewFile(plan,source,edition,new DraftFile(destination));
            return;
          }
          if(ext==".docx" && dialog.FilterIndex==2)
          {
            ReviewFile(plan,source,edition,new EditorFile(destination));
            return;
          }
          var bytes=note.Length==0 && preparedFiles.TryGetValue(item,out var ready) ? ready :
            await Task.Run(()=>ParallelDocuments.Build(item,plan.Input.Style,note));
          if(plan!=work || !enabled || plan.Current!=source || plan.Edition(source)!=edition) return;
          ParallelDocuments.SaveNew(destination,item,bytes);
          await worker.InvokeAsync(()=>RememberOutput(plan,source));
          WorkStatus("Neue Datei gespeichert");
        }
        catch(Exception) { if(plan==work) WorkStatus("Bitte einen neuen Dateinamen oder Ordner wählen"); }
        finally { saving=false; }
        return;
    }
  }
}
