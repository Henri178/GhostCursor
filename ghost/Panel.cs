using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;

namespace GhostCursor;

internal sealed class Panel
{
  private readonly Session session = new();
  private readonly Dispatcher worker;
  private readonly DispatcherTimer poll = new() { Interval = TimeSpan.FromMilliseconds(280) };
  private readonly Card card;
  internal Card Window => card;
  private bool enabled, reading, writing;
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
    if (args is ["--opensky"]) _ = Task.Run(panel.Host);
    application.Run(panel.card);
    GC.KeepAlive(instance);
  }

  internal Panel()
  {
    var started = new TaskCompletionSource<Dispatcher>(TaskCreationOptions.RunContinuationsAsynchronously);
    var thread = new Thread(() =>
    {
      started.SetResult(Dispatcher.CurrentDispatcher);
      Dispatcher.Run();
    })
    { IsBackground = true, Name = "GhostCursor Office" };
    thread.SetApartmentState(ApartmentState.STA);
    thread.Start();
    worker = started.Task.GetAwaiter().GetResult();
    card = new Card(Toggle, Skip, Accept);
    card.SourceInitialized += (_, _) => self = new WindowInteropHelper(card).Handle;
    card.Closing += (_, e) => { if (writing) e.Cancel = true; };
    card.Closed += (_, _) =>
    {
      enabled = false; revision++; poll.Stop();
      worker.BeginInvokeShutdown(DispatcherPriority.Background);
    };
    poll.Tick += async (_, _) => await Tick();
  }

  private async Task Host()
  {
    try
    {
      using var stream = Console.OpenStandardInput();
      using var reader = new System.IO.StreamReader(stream);
      while (await reader.ReadLineAsync().ConfigureAwait(false) is string command)
      {
        if (command == "close") break;
        if (command == "pause") await card.Dispatcher.InvokeAsync(() => { if (enabled && !writing) Toggle(); });
      }
    }
    catch (System.IO.IOException) { }
    await card.Dispatcher.InvokeAsync(() =>
    {
      if (!writing) card.Close();
      else { enabled = false; poll.Stop(); }
    });
  }

  private void Toggle()
  {
    if (writing) return;
    enabled = !enabled; revision++; notice = 0; displayed = null; caption = null;
    if (enabled) { Status("Auswahl in Excel oder Word markieren"); poll.Start(); }
    else
    {
      poll.Stop();
      worker.InvokeAsync(session.Clear);
      card.Welcome(true);
    }
  }

  private void Status(string label)
  {
    if (caption == label && displayed == null) return;
    displayed = null; caption = label; card.Idle(label);
  }
  private void Skip()
  {
    if (!enabled || writing) return;
    if (displayed == null) { Toggle(); return; }
    revision++;
    worker.InvokeAsync(session.Skip);
    Status("Verworfen · Warte auf neue Auswahl");
  }

  private async Task Tick()
  {
    if (!enabled || writing || reading || Environment.TickCount64 < notice) return;
    long start = revision;
    var hwnd = OfficeWindow.GetForegroundWindow();
    if (hwnd == self && displayed != null) hwnd = displayed.To.Window.Handle;
    reading = true;
    try
    {
      var state = await worker.InvokeAsync(() =>
      {
        try
        {
          var target = OfficeWindow.Inspect(hwnd);
          if (target == null && OfficeWindow.Switching(hwnd)) session.Switching();
          else session.Observe(target);
          if (target != null && ++cycles % 80 == 0) GC.Collect(2, GCCollectionMode.Optimized, false);
          return (session.Current, session.Prepared);
        }
        catch { session.Clear(); throw; }
      });
      if (start != revision || !enabled) return;
      var current = OfficeWindow.GetForegroundWindow();
      if (current != hwnd && current != self) { Status("Fenster gewechselt"); return; }
      if (state.Current is { } plan)
      {
        if (displayed != plan) { displayed = plan; caption = null; card.Offer(plan); }
      }
      else Status(state.Prepared ? "Auswahl erkannt · Bereit für PowerPoint" : "Auswahl in Excel oder Word markieren");
    }
    catch { if (enabled && start == revision) Status("Office ist beschäftigt · Auswahl prüfen"); }
    finally { reading = false; }
  }

  private async void Accept(Suggestion plan, Idea choice)
  {
    if (!enabled || writing || plan != displayed) return;
    writing = true; revision++;
    Status("Wird eingefügt …");
    bool Focused()
    {
      var foreground = OfficeWindow.GetForegroundWindow();
      return foreground == plan.To.Window.Handle || foreground == self;
    }
    string outcome;
    try
    {
      await worker.InvokeAsync(() => session.Commit(plan, choice, Focused));
      outcome = "Eingefügt · " + plan.To.Label;
    }
    catch
    {
      outcome = "Bitte Ziel und letzte Einfügung prüfen";
    }
    await card.Dispatcher.InvokeAsync(() =>
    {
      notice = Environment.TickCount64 + 3500;
      writing = false;
      if (enabled) Status(outcome); else card.Close();
    });
  }

  internal static void RenderSample(Selection x, Selection y)
  {
    var demo = new Card(() => { }, () => { }, (_, _) => { });
    var w = new OfficeWindow(0, 0, 0, "POWERPNT", "");
    var dest = new Destination(w, "", 0, 3, 0, false);
    var fake = new Source(w, "", "", x);
    demo.Export("../work/ghost-start.png");
    demo.Offer(new(fake, dest, new Intent().Rank(x), Preview.Prepare(x, Idea.Line)));
    demo.Export("../work/ghost-line.png");
    demo.Offer(new(fake with { Data = y }, dest, new Intent().Rank(y)));
    demo.Export("../work/ghost-columns.png");
    demo.Close();
  }
}
