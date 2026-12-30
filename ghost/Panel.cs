using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;

namespace GhostCursor;

internal sealed partial class Panel
{
  private Session session = new();
  private readonly Dispatcher worker;
  private readonly DispatcherTimer poll = new() { Interval = TimeSpan.FromMilliseconds(280) };
  private readonly Card card;
  internal Card Window => card;
  internal bool WaitForOffice(int milliseconds)=>worker.Thread.Join(milliseconds);
  private bool enabled, reading, writing, pauseRequested;
  private long revision, notice;
  private nint self;
  private int cycles;
  private string? caption;
  private Suggestion? displayed;

  [STAThread]
  private static void Main(string[] args)
  {
    using var instance = new Mutex(true, @"Local\GhostCursor.Office.v1", out bool fresh);
    if (!fresh) return;
    var application = new Application();
    var panel = new Panel();
    if (args is ["--opensky"])
    {
      panel.card.SetAccount("");
      panel.connecting = true;
      panel.card.Idle("Opensky wird verbunden …",false);
      _ = Task.Run(panel.Host);
    }
    else panel.card.SetAccount(null);
    application.Run(panel.card);
    // Let the STA unwind its Office proxies instead of dropping the
    // background thread as soon as the last WPF window disappears.
    panel.WaitForOffice(2500);
    GC.KeepAlive(instance);
  }

  internal Panel()
  {
    var started = new TaskCompletionSource<Dispatcher>(TaskCreationOptions.RunContinuationsAsynchronously);
    var thread = new Thread(() =>
    {
      started.SetResult(Dispatcher.CurrentDispatcher);
      Dispatcher.Run();
      // Office proxies created by the observer must be released while
      // their apartment still exists. Do this once, at shutdown only.
      GC.Collect();
      GC.WaitForPendingFinalizers();
      System.Runtime.InteropServices.Marshal.CleanupUnusedObjectsInCurrentContext();
    })
    { IsBackground = true, Name = "GhostCursor Office" };
    thread.SetApartmentState(ApartmentState.STA);
    thread.Start();
    worker = started.Task.GetAwaiter().GetResult();
    card = new Card(Toggle, Skip, Accept);
    card.Navigate = page =>
    {
      if (!writing && !connecting && card.Hosted && (!enabled || page is "assistant" or "quit"))
        Send(new { kind = "navigate", version, page });
    };
    card.ScanSkills = () => Send(new { kind = "skills", version });
    card.ActionRequested = ActOnDraft;
    card.Selected = SelectDraft;
    card.OpenParallel = ()=>OpenWork();
    card.AddJob = ()=>OpenWork(true);
    card.SwitchJob = job=>
    {
      if(enabled && studio && !writing && !saving && !reviewingSlides && jobs.Contains(job))ShowJob(job);
    };
    card.ParallelCommand = WorkCommand;
    card.ParkedCommand = OnParkedCommand;
    card.SourceInitialized += (_, _) =>
    {
      self = new WindowInteropHelper(card).Handle;
      HwndSource.FromHwnd(self)?.AddHook(ReviewMouse);
    };
    card.Closing += (_, e) => { if (writing) e.Cancel = true; };
    card.Closed += (_, _) =>
    {
      enabled = false; revision++; poll.Stop();
      ResetWork();
      worker.BeginInvokeShutdown(DispatcherPriority.Background);
    };
    poll.Tick += async (_, _) => await Tick();
  }

  private async Task Host()
  {
    try
    {
      using var stream = Console.OpenStandardInput();
      channel = new System.IO.StreamWriter(Console.OpenStandardOutput(),new System.Text.UTF8Encoding(false)){ AutoFlush = true };
      using var reader = new System.IO.StreamReader(stream);
      while (await reader.ReadLineAsync().ConfigureAwait(false) is string command)
      {
        if (command == "close") break;
        if (command == "reveal" || command=="park")
        {
          await card.Dispatcher.InvokeAsync(() =>
          {
            if (command=="park") { if (!enabled && !writing) card.Hide(); }
            else if (!card.IsVisible) card.Show();
            else if (card.WindowState == WindowState.Minimized) card.WindowState=WindowState.Normal;
          });
          continue;
        }
        if (command.StartsWith('{')) { await card.Dispatcher.InvokeAsync(() => Receive(command)); continue; }
        if (command == "pause") await card.Dispatcher.InvokeAsync(() =>
        {
          if(enabled)Toggle();
        });
      }
    }
    catch (System.IO.IOException) { }
    await card.Dispatcher.InvokeAsync(() =>
    {
      if (!writing) card.Close();
      else { placement.Reset(); enabled = false; poll.Stop(); }
    });
  }

  private void Toggle()
  {
    if(writing)
    {
      // Interrupt at the next guard without tearing down an in-flight
      // COM call. Complete the pause on the UI thread after it returns.
      pauseRequested=true;
      placement.Reset();
      card.OfficeProgress(stopping:true);
      poll.Stop();
      return;
    }
    if (connecting) return;
    enabled = !enabled; revision++; notice = 0; displayed = null; caption = null;
    ResetWork();
    DropProposal();
    requested = null;
    moreApps = card.MoreApps;
    readItems = card.MoreApps && card.ListItems;
    fields = card.Fields;
    watchApps = card.Extended;
    watchMail = card.ReadMail;
    useAnswers = card.Hosted && card.Analyses && card.Account != "";
    shared = enabled && card.Join && useAnswers;
    useStyle = enabled && card.CanUseModel && card.ShareStyle;
    design = card.StyleChoice;
    Send(new { kind = "state", version, enabled, analysis = useAnswers, shared, useStyle });
    if (enabled)
    {
      card.ResetNavigation();
      bool save = card.SaveChoices && card.LearningPath!=null, calendar = card.Availability, join = card.Join;
      var path = save ? card.LearningPath : null;
      worker.InvokeAsync(() =>
      {
        profile = new Preferences(path,save);
        session = new Session { Style = design, Choices = profile };
        flow = new Flow(profile, calendar ? Outlook.Availability : null, join: join, design: design);
      });
      Status("Bereit · Auswahl markieren"); poll.Start();
    }
    else
    {
      poll.Stop();
      card.LastSession = flow.Decisions.Total > 0 ? flow.Decisions.Summary : null;
      if (profile.StorageError) card.LastSession = "Lernprofil nicht verfügbar · nur diese Sitzung";
      worker.InvokeAsync(() =>
      {
        profile=new Preferences(enabled:false);
        session=new Session { Choices=profile };
        flow=new Flow(profile);
      });
      if(pauseRequested)card.LastSession="Unterbrochen · Bereits eingefügte Inhalte im Ziel prüfen";
      pauseRequested=false;
      card.Welcome(true);
    }
  }

  private bool FinishWrite()
  {
    writing=placingSlides=false;
    if(!enabled){card.Close();return false;}
    if(!pauseRequested)return true;
    Toggle();
    return false;
  }

  private void Status(string label,Source? sheet=null)
  {
    DropProposal();
    if (caption == label && displayed == null && ReferenceEquals(pendingSheet,sheet)) return;
    pendingSheet=sheet;
    displayed = null; caption = label; card.Idle(label,parallel:sheet!=null);
  }
  private void Skip()
  {
    if(reviewingSlides){ReviewSlides(-1);return;}
    if (!enabled || writing) return;
    if(studio) { if(work==null) ResetWork(); BackToLive(); return; }
    if (proposal is {} p && choice is {} d)
    {
      revision++;
      worker.InvokeAsync(() => flow.Finish(p, d, false));
      Status("Verworfen · Neue Auswahl markieren");
      return;
    }
    if (displayed == null) { Toggle(); return; }
    revision++;
    worker.InvokeAsync(session.Skip);
    Status("Verworfen · Warte auf neue Auswahl");
  }

  private bool checkingSheet;
  private async Task RefreshReview(nint handle)
  {
    if(card.SheetReview is not {} review || review.Destination?.Handle!=handle)
    {
      card.RefreshSideWrite(handle);
      return;
    }
    if(checkingSheet)return;
    checkingSheet=true;
    try
    {
      var state=await worker.InvokeAsync(review.InspectSheet);
      if(enabled && studio && reviewingSlides && !writing && ReferenceEquals(card.SheetReview,review) &&
         OfficeWindow.GetForegroundWindow()==handle)card.RefreshSideWrite(handle,state);
    }
    catch(OperationCanceledException) { }
    finally { checkingSheet=false; }
  }

  private async Task Tick()
  {
    if (!enabled || writing || reading || !studio && Environment.TickCount64 < notice) return;
    if(studio)
    {
      // Check the foreground and, for Excel, the reviewed worksheet identity.
      // No content sampling while Parallel is open.
      var previous=OfficeWindow.GetForegroundWindow();
      if(previous!=self)lastSlides=previous;
      if(reviewingSlides)await RefreshReview(previous);
      if(!reviewingSlides)KeepEditorActive(previous!=self && OfficeWindow.Class(previous) is "PPTFrameClass" or "XLMAIN" or "OpusApp");
      return;
    }
    long start = revision;
    var hwnd = OfficeWindow.GetForegroundWindow();
    if (hwnd==self && pendingSheet is {} sheet)
    {
      if(!ReferenceEquals(await worker.InvokeAsync(()=>session.PendingSheet),sheet) && start==revision)
        Status("Auswahl abgelaufen");
      return;
    }
    if (hwnd == self && proposal is { } held)
    {
      reading = true;
      try
      {
        if (await worker.InvokeAsync(() => flow.Expire(held)) && start == revision &&
            enabled && ReferenceEquals(proposal,held)) Status("Entwurf abgelaufen");
      }
      finally { reading = false; }
      return;
    }
    if (hwnd == self && displayed != null) hwnd = displayed.To.Window.Handle;
    reading = true;
    try
    {
      var state = await worker.InvokeAsync(() => Observe(hwnd));
      if (start != revision || !enabled) return;
      var current = OfficeWindow.GetForegroundWindow();
      if (current != hwnd && current != self) { Status("Fenster gewechselt"); return; }
      if(hwnd!=self)lastSlides=state.Active is Tool.Slides or Tool.Word or Tool.Excel or Tool.Mail or Tool.Browser?hwnd:0;
      if(state.Active is {} app && app!=recentApp)
      {
        recentApp=app;
        if(work!=null) { work.Follow(app); UpdateBadge(); }
      }
      if(state.Sheet==null && pendingSheet!=null){ pendingSheet=null; caption=null; }
      if (state.Current is { } plan)
      {
        DropProposal();
        if (displayed != plan) { displayed = plan; caption = null; card.Offer(plan); }
      }
      else if (state.Next is {} next) Present(next);
      else Status(state.Prepared ? state.Prediction ?? "Auswahl erkannt · Entwurf bereit" : "Bereit · Auswahl markieren",state.Sheet);
    }
    catch { if (enabled && start == revision) Status("Auswahl nicht verfügbar"); }
    finally { reading = false; }
  }

  private async void Accept(Suggestion plan, Idea choice)
  {
    if (!enabled || writing || plan != displayed) return;
    writing = true; revision++;
    long id=placement.Reset();
    Status("Wird eingefügt …");
    bool Focused()
    {
      var foreground = OfficeWindow.GetForegroundWindow();
      return placement.Active(id) && (foreground == plan.To.Window.Handle || foreground == self);
    }
    string outcome;
    try
    {
      await worker.InvokeAsync(() => session.Commit(plan, choice, Focused));
      outcome = "Eingefügt · " + plan.To.LabelFor(choice);
    }
    catch
    {
      outcome = "Bitte Ziel und letzte Einfügung prüfen";
    }
    await card.Dispatcher.InvokeAsync(() =>
    {
      if(!FinishWrite())return;
      notice = Environment.TickCount64 + 3500;
      Status(outcome);
    });
  }

  internal static void RenderSample(Selection x, Selection y)
  {
    var demo = new Card(() => { }, () => { }, (_, _) => { });
    var w = new OfficeWindow(0, 0, 0, "POWERPNT", "");
    var dest = new Destination(w, "", 0, 3, 0, false);
    var fake = new Source(w, "", "", x);
    demo.Hosted=demo.Unified=true; demo.Provider="ChatGPT"; demo.Welcome();
    demo.Export("../work/ghost-start.png");
    demo.Automatic = true;
    demo.Welcome();
    demo.Export("../work/ghost-enabled.png");
    demo.Automatic=false;
    demo.Page(1);
    demo.Export("../work/ghost-sources.png");
    demo.Page(3);
    demo.Export("../work/ghost-profile.png");
    demo.Page(4);
    demo.Export("../work/ghost-data.png");
    demo.Page(5);
    demo.Export("../work/ghost-memory.png");
    demo.Page(6);
    demo.Export("../work/ghost-design.png");
    var browser = new Surface(1,1,1, Tool.Browser);
    var sample = new Sample(browser, "Bitte prüfe bis Freitag die neuen Zahlen. Der Umsatz stieg im vierten Quartal um 12 Prozent. Die erste Filiale soll im Mai öffnen.");
    var choice = Drafts.Build(sample, DateTime.Now, null).Where(d => d.Kind is TaskKind.Brief or TaskKind.Tasks or TaskKind.Notes).ToArray();
    demo.Present(new(sample,new Surface(2,2,2,Tool.Word),null,choice,[Tool.Browser, Tool.Word],null), choice[1],choice[1].Body,"Lokal vorbereitet",false,false);
    demo.Export("../work/ghost-draft.png");
    var example = new Sample(browser, "Der Pilot erreicht 12 Standorte. Die Auslastung liegt bei 72 Prozent. Im Mai folgt die zweite Runde. Die Schulung beginnt am 8. Mai.");
    var series = Storyboard.Prepare([example],Design.Default)!;
    demo.Present(new(example,new Surface(2,2,2,Tool.Slides),dest,[choice[0],series],[Tool.Browser, Tool.Slides],null),series,series.Body,"PowerPoint · nach Folie 3",false,false);
    demo.Export("../work/ghost-pages.png");
    var answers = new Flow(new());
    answers.Answer("Quartal\tUmsatz\nQ1\t12,5\nQ2\t28\nQ3\t19\nQ4\t34");
    answers.Observe(new(2,2,2,Tool.Slides),null,dest);
    var chart = answers.Current!;
    demo.Present(chart,chart.Options[0],chart.Options[0].Body,"4 Zeilen · 1 Datenreihe · nur lokal\n"+dest.LabelFor(chart.Options[0].Format),false,false);
    demo.Export("../work/ghost-answer.png");
    var session=ParallelPlan.Prepare(new([new(Tool.Browser,example.Text)],new(Look.Editorial,3,true),TaskKind.Deck,true),default);
    session.Note="Den Zeitplan vor der Freigabe mit dem Team abstimmen.";
    session.Begin(1);
    demo.Studio(session,"KI arbeitet im Hintergrund …");
    demo.Export("../work/ghost-parallel.png");
    var review=new SlideReview(new(dest with {Document="Energiebericht.pptx"},20,9),SlideReview.Prepare(session),session.Input.Style,120000);
    demo.ReviewPlacement(review,()=>{},()=>{},()=>{},_=>{});
    demo.Export("../work/ghost-einfuegen.png");
    var annual=Selection.Read(new object[,]{{"Testpark","2024 · MWh","2025 · MWh"},
      {"Nord",30d,49d},{"Süd",52d,48d},{"West",17d,20d}},"A1:C4")!;
    var compared=ParallelPlan.Prepare(WorkInput.FromOffice(annual,Design.Default)!,default);
    compared.Follow(Tool.Slides);
    demo.ReviewPlacement(new(new(dest with {Document="Testpark.pptx"},4,9),SlideReview.Prepare(compared),
      Design.Default,Environment.TickCount64+120000),()=>{},()=>{},()=>{},_=>{});
    demo.Export("../work/ghost-vergleich.png");
    var table=ExcelTable.Prepare(annual);
    demo.ReviewOutput("Excel · Testpark.xlsx · Messreihe · J2:L5","12 Zellen füllen",
      table.Body,table,w with {App="EXCEL"},()=>{},()=>{},()=>{},_=>{});
    demo.Export("../work/ghost-tabelle.png");
    demo.OfficeProgress();
    demo.Export("../work/ghost-schreiben.png");
    demo.Offer(new(fake, dest, new Intent().Rank(x), Preview.Prepare(x, Idea.Line)));
    demo.Export("../work/ghost-line.png");
    demo.Offer(new(fake with { Data = y }, dest, new Intent().Rank(y)));
    demo.Export("../work/ghost-columns.png");
    demo.Close();
  }
}
