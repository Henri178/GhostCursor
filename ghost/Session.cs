namespace GhostCursor;

internal sealed class Session
{
  internal Design Style { get; set; } = Design.Default;
  internal Preferences Choices { get; init; } = new();
  private Source? sampled;
  private long touched, quietUntil, nextExcelCheck;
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
    if(!ReferenceEquals(sheet,PendingSheet)) return null;
    if(!Fresh(sheet)) { Clear(); return null; }
    if(!ReferenceEquals(sheet,PendingSheet)) return null;
    return WorkInput.FromOffice(sheet.Data,Style);
  }
  internal WorkInput? Pin(Suggestion plan)
  {
    if(!ReferenceEquals(plan,Current)) return null;
    if(!Fresh(plan.From)) { Clear(); return null; }
    if(!ReferenceEquals(plan,Current)) return null;
    return WorkInput.FromOffice(plan.From.Data,Style);
  }
  internal Session(Func<long>? clock = null) { time = clock ?? (() => Environment.TickCount64); }

  private bool Fresh(Source source)
  {
    if (time() - touched > 45000) return false;
    try { return source.Matches(source.Window.Capture(source)) && time() - touched <= 45000; }
    catch (System.Runtime.InteropServices.COMException) { return false; }
    catch (System.Runtime.InteropServices.InvalidComObjectException) { return false; }
    catch (Microsoft.CSharp.RuntimeBinder.RuntimeBinderException) { return false; }
    catch (InvalidOperationException) { return false; }
    catch (UnauthorizedAccessException) { return false; }
  }

  internal void Clear()
  {
    Current = null; sampled = null; prepared = null; image = null; dismissed = null;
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
    if (sampled == null || time() - touched > 45000) { Clear(); return; }
    if (active.App != "POWERPNT" && active.App != "WINWORD") { Clear(); return; }
    if (prepared == null && time() >= quietUntil) Prepare(sampled.Data);
    if (prepared == null) return;
    var dest = active.Target();
    if (dest == null || dest.Word && sampled.Data.Prose || dest == dismissed || time() < quietUntil) { Current = null; return; }
    // Only the visible, live Excel preview polls. Neither extend its lifetime
    // nor replace a reviewed selection with new data in the background.
    bool sameTarget = Current?.To == dest;
    if (sameTarget && (sampled.Window.App != "EXCEL" || time() < nextExcelCheck)) return;
    if (!Fresh(sampled)) { Clear(); return; }
    nextExcelCheck = time() + 1000;
    if (sameTarget) return;
    Current = new(sampled, dest, dest.Word ? intent.Rank(sampled.Data, true) : prepared, dest.Word ? null : image, Style);
  }

  internal void Commit(Suggestion plan, Idea chosen, Func<bool> focused)
  {
    if (Current == null || Current != plan || !plan.Options.Contains(chosen) || time() - touched > 45000) throw new InvalidOperationException("Vorschlag abgelaufen");
    Clear();
    if (!focused() || !Fresh(plan.From) || plan.To != plan.To.Window.Target() || time() - touched > 45000 || !focused())
      throw new InvalidOperationException("Auswahl oder Ziel geändert");
    Writer.Apply(plan, chosen, focused);
    if (!plan.To.Word) RememberChart(plan.From.Data,chosen);
  }

  internal void RememberChart(Selection data, Idea chosen)
  {
    if(!Choices.Enabled)return;
    intent.Learn(data,chosen);
    Choices.ChartChoice(data,chosen,true);
  }
}
