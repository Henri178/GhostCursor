namespace GhostCursor;

internal enum Tool { Browser, Mail, Files, Code, Word, Slides, Blender, Photoshop, Notes, Excel, Opensky }
internal enum TaskKind { Brief, Slides, Reply, Calendar, Fix, Polish, Organize, Render, Layers, Notes, Tasks }
internal record Surface(nint Handle, int Pid, long Born, Tool Tool);
internal record Sample(Surface Source, string Text, string[]? Paths = null)
{
  internal bool Same(Sample? b) => b != null && Source == b.Source && Text == b.Text &&
    (Paths ?? []).SequenceEqual(b.Paths ?? []);
}
internal record Draft(TaskKind Kind, string Title, string Body, Slot? Meeting = null, string? Manifest = null);
internal record Proposal(Sample Input, Surface Target, Destination? Office, Draft[] Options, Tool[] Route, string? Prediction)
{
  internal string RouteText => string.Join("  →  ", Route.Select(Flow.Name));
  internal bool CanInsert(Draft d) => Office != null && (Office.Word || d.Kind == TaskKind.Slides);
}

// One bounded sequence of foreground contexts. Never look back across an
// unsupported window, pause or expired selection. All drafts are snapshots.
internal sealed class Flow
{
  private readonly Func<long> clock;
  private readonly Preferences preferences;
  private readonly Func<Slot, Slot>? calendar;
  private readonly Func<DateTime> date;
  private Sample? input;
  private long first, seen;
  private bool dismissed;
  private Draft[] prepared = [];
  private readonly List<Tool> route = [];
  internal Proposal? Current { get; private set; }
  internal bool HasInput => input != null;
  internal bool IsAnswer => input?.Source.Tool == Tool.Opensky;
  internal void Answer(string text)
  {
    Clear();
    if (!Drafts.Allowed(text)) return;
    input = new(new(0, 0, 0, Tool.Opensky), text);
    seen = clock();
    first = seen - 1000;
    route.Add(Tool.Opensky);
  }

  internal bool Ready => prepared.Length != 0;
  internal string? Prediction { get; private set; }
  internal static string Name(Tool tool) => tool switch
  {
    Tool.Files => "Explorer", Tool.Slides => "PowerPoint", Tool.Mail => "Outlook",
    Tool.Notes => "Editor", Tool.Code => "VS Code", _ => tool.ToString()
  };

  internal Flow(Preferences preferences, Func<Slot, Slot>? calendar = null, Func<long>? clock = null, Func<DateTime>? date = null)
  {
    this.preferences = preferences;
    this.calendar = calendar;
    this.clock = clock ?? (() => Environment.TickCount64);
    this.date = date ?? (() => DateTime.Now);
  }

  internal void Clear()
  {
    Current = null;
    input = null;
    dismissed = false;
    route.Clear();
    prepared = [];
    Prediction = null;
  }

  internal void Switching()
  {
    Current = null;
    if (clock() - seen > 1200) Clear();
  }

  internal void Observe(Surface? active, Sample? selection, Destination? office = null)
  {
    var now = clock();
    if (active == null || selection != null && selection.Source != active) { Clear(); return; }
    if (selection != null)
    {
      if (!selection.Same(input))
      {
        Clear();
        input = selection;
        first = now;
        route.Add(active.Tool);
      }
      seen = now;
    }
    else if (input?.Source == active || now - seen > 45000) { Clear(); return; }
    if (input == null || dismissed || now - first < 420) return;
    if (!Ready)
    {
      prepared = Drafts.Build(input, date(), calendar);
      if (!Ready) { dismissed = true; return; }
      var likely = preferences.Next(input.Source.Tool, prepared);
      Prediction = likely.HasValue ? "Oft danach · " + Name(likely.Value) : null;
    }
    if (route[^1] != active.Tool)
    {
      if (route.Count == 5) { Clear(); return; }
      route.Add(active.Tool);
    }
    if (Current?.Target == active && Current.Office == office) return;
    Current = null;
    if (active == input.Source && now - first < 850) return;
    var ranked = prepared.Select(d => (draft: d, weight: Weight(d.Kind, active.Tool, input.Source.Tool)))
      .Where(x => x.weight > 0)
      .OrderByDescending(x => x.weight + preferences.Bonus(route, x.draft.Kind))
      .Select(x => x.draft).ToArray();
    if (ranked.Length > 0)
      Current = new(input, active, office, ranked, route.ToArray(), Prediction);
  }

  internal bool Valid(Proposal plan, Draft draft) =>
    ReferenceEquals(Current, plan) && plan.Options.Any(o => ReferenceEquals(o, draft)) && clock() - seen <= 45000;

  internal void Finish(Proposal plan, Draft draft, bool accepted)
  {
    if (!ReferenceEquals(plan, Current)) return;
    preferences.Learn(plan.Route, draft.Kind, accepted);
    if (IsAnswer) { Clear(); return; }
    dismissed = true;
    Current = null;
    prepared = [];
    Prediction = null;
  }

  internal static int Weight(TaskKind k, Tool to, Tool from) => (to, k) switch
  {
    (Tool.Opensky, TaskKind.Notes) when from == Tool.Opensky => 10,
    (Tool.Opensky, TaskKind.Tasks or TaskKind.Brief) when from == Tool.Opensky => 8,
    (Tool.Slides, TaskKind.Slides) => 12,
    (Tool.Word or Tool.Notes, TaskKind.Brief) => 9,
    (Tool.Word or Tool.Notes, TaskKind.Notes) => 6,
    (Tool.Word or Tool.Notes, TaskKind.Tasks) => 8,
    (Tool.Word or Tool.Notes, TaskKind.Polish) => from == to ? 11 : 7,
    (Tool.Word or Tool.Notes, TaskKind.Organize or TaskKind.Fix) => 10,
    (Tool.Mail, TaskKind.Calendar) => 12,
    (Tool.Mail, TaskKind.Reply) => 10,
    (Tool.Mail, TaskKind.Tasks or TaskKind.Brief) => 5,
    (Tool.Code, TaskKind.Fix) => 12,
    (Tool.Code, TaskKind.Notes or TaskKind.Tasks) => 6,
    (Tool.Files, TaskKind.Organize) => 10,
    (Tool.Blender, TaskKind.Render) => 12,
    (Tool.Photoshop, TaskKind.Layers) => 12,
    (Tool.Browser, TaskKind.Fix or TaskKind.Calendar) => 11,
    (Tool.Browser, TaskKind.Brief or TaskKind.Tasks) => 7,
    (Tool.Word or Tool.Notes, TaskKind.Calendar) => 10,
    (Tool.Word or Tool.Notes, TaskKind.Render or TaskKind.Layers) => 6,
    _ => 0
  };
}
