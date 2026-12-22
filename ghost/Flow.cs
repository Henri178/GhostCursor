namespace GhostCursor;

internal enum Tool { Browser, Mail, Files, Code, Word, Slides, Blender, Photoshop, Notes, Excel, Opensky, Other }
internal enum TaskKind { Brief, Slides, Reply, Calendar, Fix, Polish, Organize, Render, Layers, Notes, Tasks, Combine }
internal record Surface(nint Handle, int Pid, long Born, Tool Tool);
internal record Sample(Surface Source, string Text, string[]? Paths = null, TaskKind? Hint = null)
{
  internal bool Same(Sample? b) => b != null && Source == b.Source && Text == b.Text && Hint == b.Hint &&
    (Paths ?? []).SequenceEqual(b.Paths ?? []);
}
internal record Draft(TaskKind Kind, string Title, string Body, Slot? Meeting = null, string? Manifest = null);
internal record Proposal(Sample Input, Surface Target, Destination? Office, Draft[] Options, Tool[] Route, string? Prediction, FieldTarget? Field = null)
{
  internal string RouteText => string.Join("  →  ", Route.Select(Flow.Name));
  internal bool CanInsert(Draft d) => Office != null && (Office.Word || d.Kind is TaskKind.Slides or TaskKind.Combine);
  internal bool CanPreview(Draft d) => Target.Tool == Tool.Mail && Input.Paths == null &&
    (d.Kind == TaskKind.Reply || d.Meeting != null) && Outlook.IsClassic(Target);
  internal bool CanFill(Draft d) => Field != null && Input.Paths == null && d.Meeting == null;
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
  private Draft? combined;
  private Topic topic;
  private readonly bool join;
  internal Feedback Decisions { get; } = new();
  private long first, seen;
  private bool dismissed;
  private Draft[] prepared = [];
  private readonly List<Tool> route = [];
  internal Proposal? Current { get; private set; }
  internal bool HasInput => input != null;
  internal bool IsAnswer => input?.Source.Tool == Tool.Opensky;
  internal void Answer(string text, TaskKind? hint = null)
  {
    Clear();
    if (!Drafts.Allowed(text)) return;
    input = new(new(0, 0, 0, Tool.Opensky), text, Hint: hint);
    seen = clock();
    first = seen - 1000;
    route.Add(Tool.Opensky);
  }

  internal bool Ready => prepared.Length != 0;
  internal string? Prediction { get; private set; }
  internal static string Name(Tool tool) => tool switch
  {
    Tool.Other => "Weitere App", Tool.Files => "Explorer", Tool.Slides => "PowerPoint", Tool.Mail => "Outlook",
    Tool.Notes => "Editor", Tool.Code => "VS Code", _ => tool.ToString()
  };

  internal Flow(Preferences preferences, Func<Slot, Slot>? calendar = null, Func<long>? clock = null, Func<DateTime>? date = null, bool join = false)
  {
    this.join = join;
    this.preferences = preferences;
    this.calendar = calendar;
    this.clock = clock ?? (() => Environment.TickCount64);
    this.date = date ?? (() => DateTime.Now);
  }

  internal void Clear()
  {
    Current = null;
    input = null;
    combined = null;
    dismissed = false;
    route.Clear();
    prepared = [];
    Prediction = null;
  }

  internal bool CanTarget(Surface active) => input != null && input.Source != active &&
    !dismissed && input.Paths == null && clock() - seen <= 45000;

  internal void Switching()
  {
    Current = null;
    if (clock() - seen > 1200) Clear();
  }

  internal void Observe(Surface? active, Sample? selection, Destination? office = null, FieldTarget? field = null)
  {
    var now = clock();
    if (active == null || selection != null && selection.Source != active ||
        field != null && field.Window != active) { Clear(); return; }
    if (selection != null)
    {
      if (!selection.Same(input))
      {
        var link = join && Ready && input != null && now - seen <= 45000
          ? Context.Combine(input, selection, date()) : null;
        Clear();
        combined = link;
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
      topic = Context.Classify(input, prepared);
      if (combined != null) prepared = [..prepared, combined];
      var likely = preferences.Next(input.Source.Tool, prepared, topic);
      Prediction = likely.HasValue ? "Oft danach · " + Name(likely.Value) : null;
    }
    if (route[^1] != active.Tool)
    {
      if (route.Count == 5) { Clear(); return; }
      route.Add(active.Tool);
    }
    if (Current?.Target == active && Current.Office == office && Current.Field == field) return;
    Current = null;
    if (active == input.Source && now - first < 850) return;
    int Score(Draft draft)
    {
      var weight = Weight(draft.Kind, active.Tool, input.Source.Tool);
      if (draft.Kind == input.Hint && (weight > 0 || active.Tool == Tool.Opensky)) weight += 14;
      if (topic == Topic.Assignment && draft.Kind == TaskKind.Tasks && active.Tool is Tool.Notes or Tool.Other) weight += 3;
      return weight;
    }
    var ranked = prepared.Select(d => (draft: d, weight: Score(d)))
      .Where(x => x.weight > 0)
      .OrderByDescending(x => x.weight + preferences.Bonus(route, x.draft.Kind, topic))
      .Select(x => x.draft).ToArray();
    if (ranked.Length > 0)
      Current = new(input, active, office, ranked, route.ToArray(), Prediction, field);
  }

  internal bool Valid(Proposal plan, Draft draft) =>
    ReferenceEquals(Current, plan) && plan.Options.Any(o => ReferenceEquals(o, draft)) && clock() - seen <= 45000;

  internal void Finish(Proposal plan, Draft draft, bool accepted)
  {
    if (!ReferenceEquals(plan, Current) || !plan.Options.Any(d => ReferenceEquals(d,draft))) return;
    Decisions.Record(accepted, ReferenceEquals(draft, plan.Options[0]));
    preferences.Learn(plan.Route, draft.Kind, accepted, topic);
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
    (Tool.Other, TaskKind.Notes) => 7,
    (Tool.Other, TaskKind.Brief or TaskKind.Organize) => 9,
    (Tool.Other, TaskKind.Tasks) => 8,
    (Tool.Other, TaskKind.Fix) => 12,
    (Tool.Other or Tool.Slides or Tool.Word or Tool.Notes or Tool.Browser, TaskKind.Combine) => 8,
    (Tool.Browser, TaskKind.Notes) when from != Tool.Browser => 6,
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
