namespace GhostCursor;

internal enum Tool { Browser, Mail, Files, Code, Word, Slides, Blender, Photoshop, Notes, Excel, Opensky, Other, Chat, Notebook, Canvas, ParallelOutput }
internal enum TaskKind { Brief, Slides, Reply, Calendar, Fix, Polish, Organize, Render, Layers, Notes, Tasks, Combine,
  Message, Creative, ChartColumn, ChartLine, ChartBar, ChartTable, Deck }
internal record Surface(nint Handle, int Pid, long Born, Tool Tool);
internal record Sample(Surface Source, string Text, string[]? Paths = null, TaskKind? Hint = null)
{
  internal bool Same(Sample? b) => b != null && Source == b.Source && Text == b.Text && Hint == b.Hint &&
    (Paths ?? []).SequenceEqual(b.Paths ?? []);
}
internal record Draft(TaskKind Kind, string Title, string Body, Slot? Meeting = null, string? Manifest = null,
  SlidePage[]? Pages = null, Selection? Grid = null, Idea? Format = null);
internal record Proposal(Sample Input, Surface Target, Destination? Office, Draft[] Options, Tool[] Route, string? Prediction, FieldTarget? Field = null, int Sources = 1, long ValidUntil = long.MaxValue)
{
  internal string RouteText => string.Join("  →  ", Route.Select(Flow.Name));
  internal Tool[] Evidence { get; init; } = [];
  internal bool Tabular => TextTable.LooksLikeTable(Input.Text);
  internal bool CanInsert(Draft d) => Office != null && (d.Grid == null
    ? Office.Word || d.Kind is TaskKind.Slides or TaskKind.Combine
    : Office.Word ? d.Format == Idea.Table : Target.Tool == Tool.Slides && d.Format.HasValue);
  internal bool CanAddSlides(Draft d) => Office?.Window.App == "POWERPNT" && Target.Tool == Tool.Slides &&
    d is { Kind: TaskKind.Deck, Pages.Length: >= 2 and <= 5 };
  internal bool CanPreview(Draft d) => Target.Tool == Tool.Mail && Input.Paths == null &&
    (d.Kind is TaskKind.Reply or TaskKind.Combine || d.Meeting != null) && Outlook.IsClassic(Target);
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
  private (Sample Input,long Stamp)[] history = [];
  private readonly Design design;
  private readonly Lazy<Intent> charts = new(()=>new Intent());
  private Selection? grid;
  internal bool HasGrid => grid != null;
  internal bool MayLink => join;
  internal bool LinkedWord => history.Length != 0 && input?.Source.Tool == Tool.Word && !dismissed;
  internal bool AlreadyKnown(Sample sample) => history.Any(x => x.Input.Same(sample));
  private void Begin(Sample next,long now,bool followUp = false)
  {
    var keep = join && !dismissed && input != null && Ready && now - seen <= 45000 && Context.Related(input,next,followUp)
      ? history.Append((Input: input,Stamp: seen))
        .Where(x => now - x.Stamp <= 45000 && Context.Related(x.Input,next)).TakeLast(2).ToArray()
      : [];
    Clear();
    history = keep;
    input = next;
    first = seen = now;
    route.Add(next.Source.Tool);
  }
  private Topic topic;
  private readonly bool join;
  internal Feedback Decisions { get; } = new();
  private long first, seen;
  private bool dismissed;
  private Draft[] prepared = [];
  private readonly Dictionary<Tool,Draft[]> next = [];
  internal Draft? Anticipated => next.Values.FirstOrDefault()?.FirstOrDefault();
  internal IReadOnlyDictionary<Tool,Draft[]> PreparedTargets => next;
  private Draft? deck;
  internal bool HasDeck => deck != null && !dismissed;
  private readonly List<Tool> route = [];
  internal Proposal? Current { get; private set; }
  internal bool HasInput => input != null;
  internal bool IsAnswer => input?.Source.Tool == Tool.Opensky;
  internal void Answer(string text, TaskKind? hint = null, TaskKind? carry = null)
  {
    if (!Drafts.Allowed(text)) { Clear(); return; }
    var answer = new Sample(new(0,0,0,Tool.Opensky),text,Hint:hint);
    var now = clock();
    // In a follow-up, replace the previous answer. Re-test each older,
    // non-Opensky source without refreshing its expiry time.
    var followUp = hint == null && carry != null && join && IsAnswer && Ready &&
      !dismissed && now - seen <= 45000 && Context.Related(input!,answer,true);
    Begin(answer,now,followUp);
    if (hint == null && carry != null && (followUp || history.Length > 0))
      input = input! with { Hint = carry };
    first -= 1000;
  }

  internal bool Ready => prepared.Length != 0;
  internal string? Prediction { get; private set; }
  internal static string Name(Tool tool) => tool switch
  {
    Tool.Other => "Weitere App", Tool.Files => "Explorer", Tool.Slides => "PowerPoint", Tool.Mail => "Outlook",
    Tool.Notes => "Editor", Tool.Code => "VS Code", Tool.Notebook => "Notizen", Tool.Canvas => "Design",
    Tool.Opensky => "Assistent", _ => tool.ToString()
  };

  internal Flow(Preferences preferences, Func<Slot, Slot>? calendar = null, Func<long>? clock = null, Func<DateTime>? date = null, bool join = false, Design? design = null)
  {
    this.join = join;
    this.design = design ?? Design.Default;
    this.preferences = preferences;
    this.calendar = calendar;
    this.clock = clock ?? (() => Environment.TickCount64);
    this.date = date ?? (() => DateTime.Now);
  }

  internal void Clear()
  {
    Current = null;
    input = null;
    history = [];
    dismissed = false;
    route.Clear();
    prepared = [];
    next.Clear();
    deck = null;
    grid = null;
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
      if (!selection.Same(input)) Begin(selection,now);
      seen = now;
    }
    else if (input?.Source == active || now - seen > 45000) { Clear(); return; }
    if (input == null || dismissed || now - first < 420) return;
    bool refresh = !Ready;
    if (refresh)
    {
      grid = TextTable.Read(input);
      prepared = grid != null ? TextTable.Prepare(input,grid,charts.Value) : Drafts.Build(input, date(), calendar, design);
      if (!Ready) { dismissed = true; return; }
      topic = grid != null ? Preferences.Shape(grid) : Context.Classify(input, prepared);
    }
    if (route[^1] != active.Tool)
    {
      if (route.Count == 5) { Clear(); return; }
      route.Add(active.Tool);
      refresh = true;
    }
    if (history.Any(x => now - x.Stamp > 45000))
    {
      history = history.Where(x => now - x.Stamp <= 45000).ToArray();
      next.Clear();
      deck = null;
      refresh = true;
      Current = null;
    }
    next.TryGetValue(active.Tool,out var precomputed);
    if (refresh)
    {
      var possible = prepared.Select(d=>d.Kind).ToList();
      if (grid == null && input.Paths == null && input.Source.Tool != Tool.Code)
      {
        possible.AddRange([TaskKind.Creative,TaskKind.Message]);
        deck ??= Storyboard.Prepare(Sources(), design);
        if (deck != null) possible.Add(TaskKind.Deck);
      }
      if (history.Length > 0) possible.Add(TaskKind.Combine);
      var forecast = preferences.Forecast(route,possible,topic);
      next.Clear();
      foreach (var target in forecast)
      {
        var options = Rank(target,[..route,target]);
        if (options.Length > 0) next[target] = options;
      }
      Prediction = next.Count > 0 ? "Oft danach · " + string.Join(" oder ",next.Keys.Select(Name)) : null;
    }
    if (Current?.Target == active && Current.Office == office && Current.Field == field) return;
    Current = null;
    if (active == input.Source && now - first < 850) return;
    var ranked = precomputed ?? Rank(active.Tool,route);
    if (ranked.Length > 0)
      Current = new(input, active, office, ranked, route.ToArray(), Prediction, field, history.Length + 1,
        history.Length > 0 ? history.Min(x => x.Stamp) + 45000 : long.MaxValue)
        { Evidence = Sources().Select(x=>x.Source.Tool).ToArray() };
  }

  private Sample[] Sources() => history.Select(x=>x.Input).Append(input!).ToArray();

  internal WorkInput? Pin(Proposal plan, Draft choice)
  {
    if(!Valid(plan,choice) || !WorkInput.Eligible(plan)) return null;
    var sources=Sources().Select(x=>new SourceText(x.Source.Tool,x.Text)).ToArray();
    return new(sources,design,choice.Kind,
      sources.Length==1 && grid==null && !Foreground.LocalOnly(plan.Target.Tool),
      next.Keys.Cast<Tool?>().FirstOrDefault(),grid);
  }

  private Draft[] Rank(Tool target, IReadOnlyList<Tool> path)
  {
    var input = this.input!;
    int Score(Draft draft)
    {
      if (grid != null)
      {
        if (draft.Grid != null) return target switch
        {
          Tool.Slides => 12,
          Tool.Word or Tool.Opensky when draft.Format == Idea.Table => 12,
          _ when target==input.Source.Tool && draft.Format==Idea.Table => 10,
          _ => 0
        };
        return draft.Kind == TaskKind.Notes && target is Tool.Opensky or Tool.Word or Tool.Slides or Tool.Notes or Tool.Notebook or Tool.Chat ? 4 : 0;
      }
      var weight = Weight(draft.Kind, target, input.Source.Tool);
      if (join && target == Tool.Opensky && input.Source.Tool is Tool.Notes or Tool.Word or Tool.Browser &&
          draft.Kind is TaskKind.Notes or TaskKind.Brief or TaskKind.Tasks)
        weight = draft.Kind == TaskKind.Brief ? 9 : 6;
      if (draft.Kind == TaskKind.Combine && weight > 0 && target is Tool.Word or Tool.Slides or Tool.Mail &&
          (IsAnswer || history.Any(x => x.Input.Source.Tool == Tool.Opensky))) weight += 6;
      if (draft.Kind == input.Hint && (weight > 0 || target == Tool.Opensky)) weight += 14;
      if (topic == Topic.Assignment && draft.Kind == TaskKind.Tasks && target is Tool.Notes or Tool.Other or Tool.Notebook) weight += 3;
      return weight;
    }
    var candidates = prepared;
    var specific = target == Tool.Opensky && IsAnswer ? input.Hint switch
    {
      TaskKind.Creative => Tool.Canvas, TaskKind.Message => Tool.Chat, _ => target
    } : target;
    if (grid == null && input.Paths == null && input.Source.Tool != Tool.Code && specific is Tool.Canvas or Tool.Chat)
      candidates = [..candidates, Drafts.ForDestination(input,specific,design)];
    if (history.Length > 0 && Weight(TaskKind.Combine,target,input.Source.Tool) > 0)
      candidates = [..candidates, Context.Compose(Sources(),target,design,date())];
    if (deck != null && (target == Tool.Slides || target == Tool.Opensky && IsAnswer && input.Hint == TaskKind.Deck))
      candidates = [..candidates,deck];
    return candidates.Select(d => (draft: d, weight: Score(d)))
      .Where(x => x.weight > 0)
      .OrderBy(x => input.Hint != x.draft.Kind && preferences.Avoid(path,x.draft.Kind,topic))
      .ThenByDescending(x => x.weight + preferences.Bonus(path, x.draft.Kind, topic))
      .Select(x => x.draft).ToArray();
  }

  internal bool Valid(Proposal plan, Draft draft) =>
    ReferenceEquals(Current, plan) && clock() <= plan.ValidUntil && plan.Options.Any(o => ReferenceEquals(o, draft)) && clock() - seen <= 45000;

  // Browsing alternatives must not extend the lifetime of the selection.
  internal bool Expire(Proposal plan)
  {
    if (!ReferenceEquals(Current,plan)) return true;
    long now = clock();
    if (now <= plan.ValidUntil && now - seen <= 45000) return false;
    Clear();
    return true;
  }

  internal void Finish(Proposal plan, Draft draft, bool accepted)
  {
    if (!ReferenceEquals(plan, Current) || !plan.Options.Any(d => ReferenceEquals(d,draft))) return;
    Decisions.Record(accepted, ReferenceEquals(draft, plan.Options[0]));
    preferences.Learn(plan.Route, draft.Kind, accepted, topic);
    if (IsAnswer) { Clear(); return; }
    dismissed = true;
    grid = null;
    history = [];
    next.Clear();
    deck = null;
    Current = null;
    prepared = [];
    Prediction = null;
  }

  internal static int Weight(TaskKind k, Tool to, Tool from) => (to, k) switch
  {
    (Tool.Chat, TaskKind.Message) => 13,
    (Tool.Canvas, TaskKind.Creative) => 13,
    (Tool.Chat or Tool.Canvas or Tool.Notebook, TaskKind.Tasks) => 8,
    (Tool.Chat or Tool.Canvas or Tool.Notebook, TaskKind.Brief) => 9,
    (Tool.Chat or Tool.Canvas or Tool.Notebook, TaskKind.Notes) => 6,
    (Tool.Notebook, TaskKind.Fix or TaskKind.Organize) => 12,
    (Tool.Canvas, TaskKind.Layers) => 12,
    (Tool.Opensky, TaskKind.Notes) when from == Tool.Opensky => 10,
    (Tool.Opensky, TaskKind.Tasks or TaskKind.Brief) when from == Tool.Opensky => 8,
    (Tool.Slides, TaskKind.Slides) => 12,
    (Tool.Slides, TaskKind.Deck) => 10,
    (Tool.Chat or Tool.Notebook or Tool.Canvas, TaskKind.Combine) => 8,
    (Tool.Other, TaskKind.Notes) => 7,
    (Tool.Other, TaskKind.Brief or TaskKind.Organize) => 9,
    (Tool.Other, TaskKind.Tasks) => 8,
    (Tool.Other, TaskKind.Fix) => 12,
    (Tool.Mail or Tool.Opensky or Tool.Other or Tool.Slides or Tool.Word or Tool.Notes or Tool.Browser, TaskKind.Combine) => 8,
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
