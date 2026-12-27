using Microsoft.Win32;
using System.IO;
using System.Text.Json;

namespace GhostCursor;

internal sealed partial class Panel
{
  private CancellationTokenSource? preparation;
  private ParallelPlan? work;
  private Dictionary<WorkItem,byte[]> preparedFiles=[];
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
    if(work?.Waiting!=null) Send(new {kind="cancel",parallel=true,version});
    ++parallelId;
    work=null;
    pendingSheet=null;recentApp=null;
    preparedFiles=[];
    studio=false;
    confirmUntil=0;
    card.Badge(null);
  }
  private void WorkStatus(string text)
  {
    workHint=text;
    if(studio) card.ParallelStatus(text);
  }
  private string WorkSummary() => work?.Waiting!=null?"KI arbeitet im Hintergrund …":
    work?.Variant!=null?"KI-Entwurf bereit":"Lokal vorbereitet";
  private void UpdateBadge() => card.Badge(work?.Waiting!=null?"KI arbeitet":work?.Variant!=null?"KI bereit":"Parallel · "+work?.Current.Name);
  private async void OpenWork()
  {
    if(!enabled || writing || saving || studio || preparation!=null && work==null) return;
    var plan=proposal;
    var item=choice;
    var office=displayed;
    var sheet=pendingSheet;
    if(work==null && (plan==null || item==null) && office==null && sheet==null) return;
    studio=true;
    long rev=++revision;
    DropProposal();
    displayed=null;caption=null;pendingSheet=null;
    if(work!=null)
    {
      if(plan!=null) work.Follow(plan.Target.Tool);
      else if(office!=null) work.Follow(office.To.Word?Tool.Word:Tool.Slides);
      card.Studio(work,workHint);
      return;
    }
    preparation=new();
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
      var batch=await Task.Run(()=>
      {
        var result=ParallelPlan.Prepare(input,token);
        var files=new Dictionary<WorkItem,byte[]>();
        foreach(var draft in result.Items)
        {
          token.ThrowIfCancellationRequested();
          files[draft]=ParallelDocuments.Build(draft,input.Style,"");
        }
        return (result,files);
      },token);
      if(token.IsCancellationRequested || rev!=revision || !enabled) return;
      (work,preparedFiles)=batch;
      confirmUntil=0;
      UpdateBadge();
      card.Studio(work,workHint=WorkSummary());
    }
    catch(Exception) when(!token.IsCancellationRequested)
    {
      ResetWork();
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
    if(!work.Resolve(id,text)) return;
    UpdateBadge();
    WorkStatus(work.Variant!=null?"KI-Entwurf bereit · Dein Text bleibt erhalten":"KI nicht verfügbar · Erneut versuchen");
  }
  private async void WorkCommand(string action)
  {
    if(!studio || work is not {} plan || !enabled || saving) return;
    if(action!="forget")confirmUntil=0;
    switch(action)
    {
      case "back": BackToLive();return;
      case "review": ReviewSlides(0);return;
      case "forget":
        if(confirmUntil<=Environment.TickCount64)
        {
          confirmUntil=Environment.TickCount64+5000;
          WorkStatus("Zum Löschen erneut klicken");
          return;
        }
        ResetWork();
        BackToLive();return;
      case "cancel":
        if(plan.Resolve(parallelId,null))
        {
          Send(new {kind="cancel",version,parallel=true});
          UpdateBadge();WorkStatus("KI gestoppt · Lokale Entwürfe bleiben");
        }
        return;
      case "ask":
        if(!plan.CanAsk || !card.CanUseModel || channel==null) return;
        var style=useStyle?new {look=plan.Input.Style.Look.ToString(),points=plan.Input.Style.Points,formal=plan.Input.Style.Formal}:null;
        var id=plan.Begin(++parallelId);
        Send(new {kind="draft",parallel=true,version,id,task=plan.Current.ModelTask.ToString(),
          text=plan.Input.Sources[0].Text,style});
        WorkStatus(WorkSummary());UpdateBadge();
        try { await Task.Delay(TimeSpan.FromSeconds(48),preparation!.Token); }
        catch(OperationCanceledException) { return; }
        if(work==plan && plan.Resolve(id,null))
        {
          Send(new {kind="cancel",parallel=true,version});
          UpdateBadge();WorkStatus("Zeit abgelaufen · Noch einmal versuchen");
        }
        return;
      case "variant":
        if(plan.Variant!=null) plan.Choose(plan.Variant);
        goto case "show";
      case "show":
        card.Studio(plan,workHint=WorkSummary());return;
      case "save":
        saving=true;
        var item=plan.ForExport;
        if(string.IsNullOrWhiteSpace(item.Body)) { saving=false; WorkStatus("Bitte zuerst Text ergänzen");return; }
        var note=plan.Note;
        try
        {
          string ext=item.Extension;
          var dialog=new SaveFileDialog {DefaultExt=ext,AddExtension=true,OverwritePrompt=false,
            Filter=ext==".pptx"?"PowerPoint (*.pptx)|*.pptx":"Word (*.docx)|*.docx",
            Title="Als neue Datei speichern",FileName="GhostCursor - "+item.Name+ext};
          if(dialog.ShowDialog(card)!=true || plan!=work || !enabled) return;
          var bytes=note.Length==0 && preparedFiles.TryGetValue(item,out var ready) ? ready :
            await Task.Run(()=>ParallelDocuments.Build(item,plan.Input.Style,note));
          if(plan!=work || !enabled || plan.ForExport!=item || plan.Note!=note) return;
          ParallelDocuments.SaveNew(dialog.FileName,item,bytes);
          WorkStatus("Neue Datei gespeichert");
        }
        catch(Exception) { if(plan==work) WorkStatus("Bitte einen neuen Dateinamen oder Ordner wählen"); }
        finally { saving=false; }
        return;
    }
  }
}
