namespace GhostCursor;

internal sealed class Session
{
  internal Design Style { get; set; } = Design.Default;
  internal Preferences Choices { get; init; } = new();
  private Source? sampled;
  private OfficeWindow? sourceWindow;
  private long touched, quietUntil;
  private Idea[]? prepared;
  private System.Windows.Media.Imaging.BitmapSource? image;
  private void Prepare(Selection data)
  {
    if (prepared != null) return;
    var options = Choices.Order(data,intent.Rank(data));
    image = Preview.Prepare(data, options[0], Style);
    prepared = options;
  }
  private Destination? dismissed;
  private readonly Intent intent = new();
  private readonly Func<long> time;
  internal Suggestion? Current { get; private set; }
  internal bool Prepared => prepared != null;
  internal Source? PendingSheet => Prepared && sampled?.Window.App=="EXCEL" && Current==null &&
    time()-touched<=45000 ? sampled : null;
  internal WorkInput? PinSheet(Source sheet)
  {
    if(!ReferenceEquals(sheet,PendingSheet) || !sheet.Matches(sheet.Window.Capture()) ||
       !ReferenceEquals(sheet,PendingSheet)) return null;
    return WorkInput.FromOffice(sheet.Data,Style);
  }
  internal WorkInput? Pin(Suggestion plan)
  {
    if(!ReferenceEquals(plan,Current) || time()-touched>45000 ||
       !plan.From.Matches(plan.From.Window.Capture())) return null;
    return WorkInput.FromOffice(plan.From.Data,Style);
  }
  internal Session(Func<long>? clock = null) { time = clock ?? (() => Environment.TickCount64); }

  internal void Clear()
  {
    Current = null; sampled = null; sourceWindow = null; prepared = null; image = null; dismissed = null;
  }
  internal void Skip()
  {
    if (Current is { To.Word: false } plan) Choices.ChartChoice(plan.From.Data,plan.Options[0],false);
    dismissed = Current?.To;
    Current = null;
    quietUntil = time() + 900;
  }
  // Alt+Tab and taskbar clicks can briefly take foreground focus.
  internal void Switching()
  {
    Current = null;
    if (time() - touched > 1200) Clear();
  }

  internal void Observe(OfficeWindow? active)
  {
    if (active == null) { Clear(); return; }
    if (active.App == "EXCEL" || active.App == "WINWORD" &&
        (sampled?.Window.App != "EXCEL" || active.Target() == null))
    {
      Current = null;
      var next = active.Capture();
      sourceWindow = active;
      if (next == null) { Clear(); return; }
      if (!next.Matches(sampled))
      {
        sampled = next; prepared = null; image = null; Current = null; dismissed = null;
        quietUntil = time() + 180;
      }
      else if (time() >= quietUntil) Prepare(next.Data);
      touched = time();
      return;
    }
    if (sampled == null || time() - touched > 45000 || sourceWindow == null) { Clear(); return; }
    if (active.App != "POWERPNT" && active.App != "WINWORD") { Clear(); return; }
    if (prepared == null && time() >= quietUntil) Prepare(sampled.Data);
    if (prepared == null) return;
    var dest = active.Target();
    if (dest == null || dest.Word && sampled.Data.Prose || dest == dismissed || time() < quietUntil) { Current = null; return; }
    if (Current?.To == dest) return;
    if (!sampled.Matches(sourceWindow.Capture())) { Clear(); return; }
    Current = new(sampled, dest, dest.Word ? intent.Rank(sampled.Data, true) : prepared, dest.Word ? null : image, Style);
  }

  internal void Commit(Suggestion plan, Idea chosen, Func<bool> focused)
  {
    if (Current == null || Current != plan || !plan.Options.Contains(chosen) || time() - touched > 45000) throw new InvalidOperationException("Vorschlag abgelaufen");
    Clear();
    if (!focused() || !plan.From.Matches(plan.From.Window.Capture()) || plan.To != plan.To.Window.Target() || !focused())
      throw new InvalidOperationException("Auswahl oder Ziel geändert");
    Writer.Apply(plan, chosen, focused);
    if (!plan.To.Word)
    {
      intent.Learn(plan.From.Data, chosen);
      Choices.ChartChoice(plan.From.Data,chosen,true);
    }
  }
}
