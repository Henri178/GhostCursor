using System.IO;
using System.Text.Json;
using System.Windows;
using Microsoft.Win32;

namespace GhostCursor;

internal sealed partial class Panel
{
  private Flow flow = new(new());
  private Preferences profile = new();
  private Proposal? proposal;
  private Draft? choice;
  private string? improved, feedback;
  private StreamWriter? channel;
  private int host, version, job;
  private long due;
  private bool pending, shared, connecting, useStyle;
  private int frame;
  private long frameSince;
  private Design design = Design.Default;

  private void Share()
  {
    if (!shared) return;
    if (proposal == null || choice == null || Foreground.LocalOnly(proposal.Target.Tool) ||
        (!Assisted(proposal,choice) && choice.Kind != TaskKind.Combine) ||
        proposal.Input.Source.Tool is not (Tool.Browser or Tool.Word or Tool.Opensky or Tool.Notes))
    {
      Send(new { kind = "context", version });
      frameSince = 0;
      return;
    }
    frameSince = Environment.TickCount64;
    var goal = choice.Kind == TaskKind.Combine ? proposal.Target.Tool switch
      { Tool.Slides => TaskKind.Slides, Tool.Mail => TaskKind.Reply, _ => TaskKind.Brief } : choice.Kind;
    Send(new { kind = "context", version, id = ++frame, goal = goal.ToString() });
  }
  private WeakReference<Sample>? requested;
  private volatile bool watchApps, watchMail, useAnswers, moreApps, readItems, fields;

  private void Send(object message)
  {
    try { channel?.WriteLine(JsonSerializer.Serialize(message)); }
    catch (IOException) { }
  }

  private void Receive(string line)
  {
    if (line.Length > 30000) return;
    try
    {
      using var doc = JsonDocument.Parse(line);
      var m = doc.RootElement;
      var kind = m.GetProperty("kind").GetString();
      int v = m.GetProperty("version").GetInt32();
      if (kind == "hello")
      {
        if (v <= version) return;
        if (writing) { placement.Reset(); enabled = false; poll.Stop(); return; }
        if (enabled) Toggle();
        host = m.GetProperty("pid").GetInt32();
        version = v;
        card.Hosted = true;
        card.Unified = m.TryGetProperty("unified",out var joined) && joined.ValueKind==JsonValueKind.True;
        card.Provider = m.GetProperty("service").GetString() ?? "";
        card.Automatic = false;
        card.SetAccount(card.Provider == "ChatGPT" ? "" : null);
        connecting = m.TryGetProperty("resolving",out var pendingProfile) && pendingProfile.GetBoolean();
        if (connecting) card.Idle("ChatGPT-Profil wird geprüft …",false);
        else card.Welcome();
        return;
      }
      if (v != version) return;
      if(kind=="job")
      {
        if(m.TryGetProperty("action",out var action) && action.ValueKind==JsonValueKind.String)
          DirectJob(action.GetString()!);
        return;
      }
      if(kind=="textReview")
      {
        if(m.TryGetProperty("target",out var target))
        {
          if(target.GetString()=="word")ReviewText(Tool.Word);
          else if(target.GetString()=="excel")ReviewText(Tool.Excel);
          else if(target.GetString()=="excel-table")ReviewText(Tool.Excel,tableOnly:true);
        }
        return;
      }
      if(kind=="slideReview")
      {
        if(!m.TryGetProperty("index",out var index) || !index.TryGetInt32(out int after))return;
        // A rejected or restricted instruction cancels only an active
        // review or write. It must not consume an unrelated parked target.
        if(m.TryGetProperty("activeOnly",out var limited) &&
          (after!=-1 || limited.ValueKind!=JsonValueKind.True || !reviewingSlides && !placingSlides))return;
        ReviewSlides(after);
        return;
      }
      if(m.TryGetProperty("parallel",out var parallel) && parallel.ValueKind==JsonValueKind.True)
      {
        ReceiveWork(m,kind);
        return;
      }
      if (kind == "identity" && card.Provider == "ChatGPT" && !writing)
      {
        var key = m.TryGetProperty("key",out var k) ? k.GetString() ?? "" : "";
        if (enabled) Toggle();
        connecting = false;
        card.SetAccount(key);
        card.Welcome();
        return;
      }
      if (kind == "skills" && !enabled && !writing && card.Provider == "ChatGPT")
      {
        if (!m.GetProperty("available").GetBoolean())
        {
          card.SuggestStyle?.Invoke("Anmeldung oder Skills nicht verfügbar.", null);
          return;
        }
        var areas = m.GetProperty("areas").EnumerateArray().Select(a => a.GetString() switch
          { "Slides" => "Folien", "Table" => "Tabellen", "Reply" => "Mail", "Design" => "Design", _ => "" })
          .Where(s => s != "").ToArray();
        string status = areas.Length == 0 ? "Keine passenden Skills." : "Skills · " + string.Join(", ",areas);
        var candidate = card.StyleChoice;
        bool found = false;
        if (m.TryGetProperty("look",out var look) && look.GetInt32() is >= 0 and <= 2)
          { candidate = candidate with { Look = (Look)look.GetInt32() }; found = true; }
        if (m.TryGetProperty("points",out var points) && points.GetInt32() is >= 3 and <= 5)
          { candidate = candidate with { Points = points.GetInt32() }; found = true; }
        if (m.TryGetProperty("formal",out var formal))
          { candidate = candidate with { Formal = formal.GetBoolean() }; found = true; }
        card.SuggestStyle?.Invoke(status + (found ? "" : "\nKeine eindeutige persönliche Stilvorgabe."), found ? candidate : null);
        return;
      }
      if (!enabled || writing && kind == "answer") return;
      if (kind == "answer" && useAnswers)
      {
        var answer = m.GetProperty("text").GetString();
        if (answer != null && Drafts.Allowed(answer))
        {
          if(!studio)
          {
            revision++; notice = 0;
            Status("Opensky · Entwurf bereit");
          }
          TaskKind? Hint(string name) => m.TryGetProperty(name, out var intent) && intent.ValueKind == JsonValueKind.String
            ? intent.GetString() switch
            {
              "Tasks" => TaskKind.Tasks, "Slides" => TaskKind.Slides, "Brief" => TaskKind.Brief,
              "Reply" => TaskKind.Reply, "Fix" => TaskKind.Fix, "Calendar" => TaskKind.Calendar,
              "Creative" => TaskKind.Creative, "Message" => TaskKind.Message, "Deck" => TaskKind.Deck,
              "Polish" => TaskKind.Polish, "Notes" => TaskKind.Notes, _ => null
            } : null;
          var hint = Hint("intent");
          var carry = shared ? Hint("carry") : null;
          worker.InvokeAsync(() => { session.Clear(); flow.Answer(answer, hint, carry); });
        }
        return;
      }
      if (!pending || proposal == null || choice == null || m.GetProperty("id").GetInt32() != job) return;
      pending = false;
      if (kind == "result" && m.GetProperty("text").GetString() is string result && Drafts.Allowed(result))
      {
        improved = result;
        feedback = card.Provider + (m.TryGetProperty("model", out var model) ? " · " + model.GetString() : "");
      }
      else feedback = "KI nicht verfügbar · Lokaler Entwurf";
      ShowDraft();
    }
    catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException or FormatException) { }
  }

  private void CancelModel()
  {
    if (pending) Send(new { kind = "cancel", version });
    job++; pending = false;
    improved = feedback = null;
  }

  private void DropProposal()
  {
    if (proposal == null) return;
    CancelModel(); choice = null; proposal = null; Share();
  }

  internal static bool Assisted(Proposal p, Draft d) =>
    !p.Tabular && !Foreground.LocalOnly(p.Input.Source.Tool) && !Foreground.LocalOnly(p.Target.Tool) &&
    p.Input.Paths == null && d.Kind is TaskKind.Brief or TaskKind.Reply or TaskKind.Slides or TaskKind.Tasks or TaskKind.Fix or TaskKind.Notes or TaskKind.Polish;

  private void SelectDraft(Draft item)
  {
    if (proposal == null || !proposal.Options.Any(o=>ReferenceEquals(o,item))) return;
    CancelModel();
    choice = item;
    Share();
    due = Environment.TickCount64 + 1600;
    ShowDraft();
  }

  private void ShowDraft()
  {
    if (proposal == null || choice == null) return;
    var status = pending ? card.Provider + " erstellt Entwurf …" : feedback ??
      (proposal.Input.Source.Tool == Tool.Opensky ? "Aus Opensky" : "Lokal vorbereitet");
    if (choice.Kind == TaskKind.Combine) status = proposal.Sources + " Quellen · nur lokal";
    if (choice.Grid is { } grid)
      status = $"{grid.Count} Zeilen · {grid.Series} {(grid.Series == 1 ? "Datenreihe" : "Datenreihen")} · nur lokal";
    else if (proposal.Tabular) status = "Nur lokal";
    if (choice.Kind == TaskKind.Deck) status = proposal.CanAddSlides(choice)
      ? $"PowerPoint · nach Folie {proposal.Office!.Index}" : "Lokaler Entwurf";
    if (choice.Manifest != null) status = "Importliste mit lokalen Dateipfaden";
    if (choice.Meeting != null) status = "Entwurf · keine Einladung";
    if (proposal.CanInsert(choice)) status += "\n" + proposal.Office!.LabelFor(choice.Format);
    if (proposal.CanFill(choice)) status += "\nLeeres Feld · " + Flow.Name(proposal.Target.Tool);
    card.Present(proposal, choice, improved ?? choice.Body, status, pending, improved != null);
  }

  private void Present(Proposal p)
  {
    if (!ReferenceEquals(proposal, p))
    {
      proposal = p; caption = null; displayed = null;
      SelectDraft(p.Options[0]);
    }
    if (card.Automatic && choice != null && !pending && improved == null && Assisted(p, choice) &&
        p.Input.Source.Tool != Tool.Opensky && p.Input.Source.Tool != Tool.Mail && p.Target.Tool != Tool.Other &&
        (requested == null || !requested.TryGetTarget(out var old) || !p.Input.Same(old)) && Environment.TickCount64 >= due) Ask();
  }

  private void Ask()
  {
    if (proposal == null || choice == null || pending || channel == null ||
        !card.CanUseModel || !Assisted(proposal, choice)) return;
    requested = new(proposal.Input);
    pending = true;
    if (frameSince != 0 && Environment.TickCount64 - frameSince >= 40000) Share();
    var style = useStyle ? new { look = design.Look.ToString(), points = design.Points, formal = design.Formal } : null;
    if (frameSince != 0 && shared)
      Send(new { kind = "draft", id = ++job, version, frame, task = choice.Kind.ToString(), text = proposal.Input.Text, style });
    else Send(new { kind = "draft", id = ++job, version, task = choice.Kind.ToString(), text = proposal.Input.Text, style });
    ShowDraft();
  }

  private async void ActOnDraft(string action)
  {
    if (writing || !enabled || proposal is not { } p || choice is not { } selected) return;
    if (action == "original") { CancelModel(); ShowDraft(); return; }
    var body = improved ?? selected.Body;
    long id=placement.Reset();
    bool Focused()
    {
      nint h = OfficeWindow.GetForegroundWindow();
      return placement.Active(id) && (h == p.Target.Handle || h == self);
    }
    writing = true; revision++;
    string? outcome = null;
    try
    {
      if (!await worker.InvokeAsync(() => flow.Valid(p, selected) && Focused() &&
          (p.Target.Handle == self && p.Target.Tool == Tool.Opensky ||
           Foreground.Inspect(p.Target.Handle, OfficeWindow.Inspect(p.Target.Handle), host, moreApps) == p.Target)) ||
         !placement.Active(id))
        throw new InvalidOperationException();
      if (action == "model")
      {
        // A local provider may answer before the next dispatcher cycle.
        writing = false;
        Ask();
        return;
      }
      if (pending) CancelModel();
      if (action == "copy")
      {
        Clipboard.SetText(body);
        outcome = "Text kopiert";
      }
      else if (action == "fill" && fields && p.CanFill(selected))
      {
        await worker.InvokeAsync(() => p.Field!.Fill(body, self, () => placement.Active(id) && flow.Valid(p, selected)));
        outcome = "Textfeld ausgefüllt";
      }
      else if (action == "outlook" && p.CanPreview(selected))
      {
        await worker.InvokeAsync(() => Outlook.Preview(p.Target, selected with { Body = body },
          () => flow.Valid(p,selected) && Focused()));
        outcome = "In Outlook geöffnet · bitte prüfen";
      }
      else if (action == "slides" && p.CanAddSlides(selected))
      {
        await worker.InvokeAsync(() => Storyboard.Insert(p.Office!,selected,design,()=>Focused() && flow.Valid(p,selected)));
        outcome = $"{selected.Pages!.Length} Folien eingefügt";
      }
      else if (action == "insert" && p.CanInsert(selected) && selected.Grid is { } grid && selected.Format is { } format)
      {
        await worker.InvokeAsync(() => Writer.ApplyData(p.Office!,grid,format,()=>Focused() && flow.Valid(p,selected),design));
        outcome = "Eingefügt · " + p.Office!.LabelFor(format);
      }
      else if (action == "insert" && p.CanInsert(selected))
      {
        await worker.InvokeAsync(() => Writer.InsertText(p.Office!, selected with { Body = body }, () => Focused() && flow.Valid(p,selected), design));
        outcome = "Eingefügt · " + p.Office!.Label;
      }
      else if (action == "ics" && selected.Meeting != null || action == "manifest" && selected.Manifest != null)
      {
        var cal = action == "ics";
        var dialog = new SaveFileDialog { FileName = cal ? "Termin.ics" : "GhostCursor.txt",
          Filter = cal ? "Kalenderdatei|*.ics" : "Importliste|*.txt", AddExtension = true };
        if (dialog.ShowDialog(card) != true || !placement.Active(id)) return;
        string destination=dialog.FileName;
        await worker.InvokeAsync(()=>DraftExport.Save(destination,selected,cal,
          ()=>Focused() && flow.Valid(p,selected)));
        outcome = cal ? "Terminentwurf gespeichert" : "Importliste gespeichert";
      }
      else return;
      await worker.InvokeAsync(() => flow.Finish(p, selected, true));
    }
    catch { outcome = "Aktion nicht bestätigt · Ziel prüfen"; }
    finally
    {
      await card.Dispatcher.InvokeAsync(() =>
      {
        if (FinishWrite() && outcome != null) { notice = Environment.TickCount64 + 2400; Status(outcome); }
      });
    }
  }

  private (Suggestion? Current, bool Prepared, Proposal? Next, string? Prediction, Tool? Active,Source? Sheet) Observe(nint hwnd)
  {
    try
    {
      var window = OfficeWindow.Inspect(hwnd);
      if (window == null && OfficeWindow.Switching(hwnd))
      {
        session.Switching(); flow.Switching();
        return (null, session.Prepared || flow.Ready, null, null,null,null);
      }
      var surface = Foreground.Inspect(hwnd, window, host, moreApps);
      // Invoking a button or resizing the active card can keep the card
      // itself in the foreground while a completed host reply arrives.
      if (hwnd == self && flow.IsAnswer)
        surface = new Surface(self, Environment.ProcessId, 0, Tool.Opensky);
      if (window?.App == "EXCEL") flow.Clear();
      // A linked Word excerpt must not be hidden by the simpler Office-only suggestion.
      if ((flow.LinkedWord || flow.HasDeck || flow.HasGrid) && window?.App == "POWERPNT") session.Clear();
      else session.Observe(window);
      if (session.Current != null || surface == null || surface.Tool == Tool.Excel)
      {
        flow.Clear();
        return (session.Current, session.Prepared, null, null,surface?.Tool,surface?.Tool==Tool.Excel?session.PendingSheet:null);
      }
      if (watchApps || watchMail || useAnswers || moreApps)
      {
        Sample? sample = null;
        if ((!flow.IsAnswer || flow.MayLink && surface.Tool is Tool.Notes or Tool.Word or Tool.Browser) && (Foreground.LocalOnly(surface.Tool) ? moreApps : watchApps || watchMail && surface.Tool == Tool.Mail))
        {
          sample = Foreground.Capture(surface, window, watchMail, readItems);
          if (flow.IsAnswer && sample != null && flow.AlreadyKnown(sample)) sample = null;
        }
        if (OfficeWindow.GetForegroundWindow() != hwnd) { flow.Clear(); session.Clear(); return default; }
        var dest = flow.HasInput && sample == null && window != null ? window.Target() : null;
        var field = fields && sample == null && flow.CanTarget(surface) ? FieldTarget.Inspect(surface) : null;
        if (OfficeWindow.GetForegroundWindow() != hwnd) { flow.Clear(); session.Clear(); return default; }
        flow.Observe(surface, sample, dest, field);
      }
      if (++cycles % 80 == 0) GC.Collect(2, GCCollectionMode.Optimized, false);
      return (null, session.Prepared || flow.Ready, flow.Current, flow.Prediction,surface.Tool,null);
    }
    catch { session.Clear(); flow.Clear(); throw; }
  }
}
