using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace GhostCursor;

internal record Slot(DateTime Start, int Minutes, bool? Busy = null, DateTime? Alternative = null)
{
  internal DateTime End => Start.AddMinutes(Minutes);
  internal string Description =>
    $"{Start:dd.MM.yyyy · HH:mm}–{End:HH:mm} Uhr · Ortszeit\n{Minutes} Minuten\n\n" +
    (Busy == null ? "Belegung unbekannt · Kalender prüfen" : Busy == false ?
      "Im Outlook-Standardkalender ist kein Konflikt sichtbar." :
      "Im Outlook-Standardkalender belegt." + (Alternative == null ? "" : $"\nMögliche Alternative · {Alternative:HH:mm} Uhr"));

  internal static Slot? Parse(string text, DateTime now)
  {
    const RegexOptions opts = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    var dates = Regex.Matches(text, @"(?<!\d)(?:\d{1,2}\.\d{1,2}\.\d{4}|\d{4}-\d{2}-\d{2}|heute|morgen|übermorgen|montag|dienstag|mittwoch|donnerstag|freitag|samstag|sonntag)\b", opts);
    var times = Regex.Matches(text, @"(?<![\d:])([01]?\d|2[0-3])(?::([0-5]\d)(?:\s*Uhr)?|\s*Uhr)\b", opts);
    if (dates.Count != 1 || times.Count != 1 ||
        Regex.IsMatch(text, @"\b(UTC|GMT|CET|CEST|MEZ|MESZ|EST|PST|abgesagt|cancelled|abgelehnt)\b|(?<=\d)[+-]\d\d:?\d\d", opts)) return null;
    string day = dates[0].Value.ToLowerInvariant();
    var days = new[] { "sonntag", "montag", "dienstag", "mittwoch", "donnerstag", "freitag", "samstag" };
    DateTime date;
    int index = Array.IndexOf(days, day);
    if (index >= 0) date = now.Date.AddDays((index - (int)now.DayOfWeek + 7) % 7);
    else if (day is "heute" or "morgen" or "übermorgen")
      date = now.Date.AddDays(day == "heute" ? 0 : day == "morgen" ? 1 : 2);
    else if (!DateTime.TryParseExact(day, ["d.M.yyyy", "yyyy-MM-dd"], CultureInfo.InvariantCulture, DateTimeStyles.None, out date)) return null;
    var t = times[0].Groups;
    var start = DateTime.SpecifyKind(date.AddHours(int.Parse(t[1].Value)).AddMinutes(t[2].Success ? int.Parse(t[2].Value) : 0), DateTimeKind.Unspecified);
    var length = Regex.Match(text, @"\b(\d{1,4})\s*(min(?:uten)?|std|stunden?)\b", opts);
    int minutes = length.Success ? int.Parse(length.Groups[1].Value) * (length.Groups[2].Value.StartsWith("m", StringComparison.OrdinalIgnoreCase) ? 1 : 60) : 30;
    if (start <= now || start > now.AddYears(2) || minutes is < 5 or > 480) return null;
    var zone = TimeZoneInfo.Local;
    for (int i = 0; i <= minutes; i++)
      if (zone.IsInvalidTime(start.AddMinutes(i)) || zone.IsAmbiguousTime(start.AddMinutes(i))) return null;
    return new(start, minutes);
  }

  internal Slot Compare(IReadOnlyList<(DateTime Start, DateTime End)> busy)
  {
    bool Blocked(DateTime at) => busy.Any(x => x.Start < at.AddMinutes(Minutes) && x.End > at);
    if (!Blocked(Start)) return this with { Busy = false };
    for (var next = Start.AddMinutes(15); next.AddMinutes(Minutes) <= Start.Date.AddHours(18); next = next.AddMinutes(15))
      if (!Blocked(next)) return this with { Busy = true, Alternative = next };
    return this with { Busy = true };
  }

  internal string Ics()
  {
    static string Utc(DateTime time) => time.ToUniversalTime().ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);
    return string.Join("\r\n", "BEGIN:VCALENDAR", "VERSION:2.0", "PRODID:-//GhostCursor//Calendar//DE", "BEGIN:VEVENT",
      $"UID:{Guid.NewGuid():N}@ghostcursor.local", "DTSTAMP:" + Utc(DateTime.UtcNow), "DTSTART:" + Utc(Start), "DTEND:" + Utc(End),
      "SUMMARY:Termin (Entwurf)", "STATUS:TENTATIVE", "END:VEVENT", "END:VCALENDAR", "");
  }
}

internal static class Outlook
{
  [DllImport("oleaut32.dll", PreserveSig = false)]
  private static extern void GetActiveObject(ref Guid id, nint reserved, [MarshalAs(UnmanagedType.IUnknown)] out object app);
  private static object Running()
  {
    var id = new Guid("0006F03A-0000-0000-C000-000000000046");
    GetActiveObject(ref id, 0, out object app);
    return app;
  }

  // Read only time boundaries and busy status. Never start or log into Outlook.
  internal static Slot Availability(Slot slot)
  {
    try
    {
      dynamic app = Running();
      dynamic items = app.Session.GetDefaultFolder(9).Items;
      items.Sort("[Start]");
      items.IncludeRecurrences = true;
      static string Local(DateTime d) => d.ToString("g", CultureInfo.CurrentCulture).Replace("'", "''");
      var limit = slot.End > slot.Start.Date.AddDays(1) ? slot.End : slot.Start.Date.AddDays(1);
      dynamic day = items.Restrict($"[Start] < '{Local(limit)}' AND [End] > '{Local(slot.Start.Date)}'");
      var intervals = new List<(DateTime, DateTime)>();
      dynamic? item = day.GetFirst();
      for (int n = 0; item != null; n++)
      {
        if (n >= 256) return slot;
        if ((int)item.BusyStatus != 0) intervals.Add(((DateTime)item.Start, (DateTime)item.End));
        item = day.GetNext();
      }
      return slot.Compare(intervals);
    }
    catch { return slot; }
  }

  [ComImport, Guid("00000114-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  private interface IOleWindow
  {
    void GetWindow(out nint handle);
    void ContextSensitiveHelp(int enterMode);
  }

  internal static bool IsClassic(Surface surface)
  {
    if (surface.Tool != Tool.Mail) return false;
    try
    {
      using var process = System.Diagnostics.Process.GetProcessById(surface.Pid);
      return process.ProcessName.Equals("OUTLOOK", StringComparison.OrdinalIgnoreCase) && process.StartTime.Ticks == surface.Born;
    }
    catch { return false; }
  }

  internal static void Preview(Surface target, Draft draft, Func<bool> valid)
  {
    if (!IsClassic(target) || !valid()) throw new InvalidOperationException();
    dynamic app = Running();
    dynamic explorer = app.ActiveExplorer();
    ((IOleWindow)(object)explorer).GetWindow(out nint hwnd);
    if (hwnd != target.Handle || !valid()) throw new InvalidOperationException();
    PreviewItem((object)app, draft, valid);
  }

  // Construct a fresh inspector. No source mail is modified, and no
  // recipients, Send, Save or calendar invitations are requested.
  internal static void PreviewItem(dynamic app, Draft draft, Func<bool> valid)
  {
    if (!valid()) throw new InvalidOperationException();
    dynamic item;
    if (draft.Kind == TaskKind.Calendar && draft.Meeting is { } time && time.Start > DateTime.Now)
    {
      item = app.CreateItem(1);
      item.Subject = "Terminvorschlag";
      item.Start = time.Start;
      item.Duration = time.Minutes;
      item.BusyStatus = 1;
    }
    else if (draft.Kind is TaskKind.Reply or TaskKind.Combine && Drafts.Allowed(draft.Body))
    {
      item = app.CreateItem(0);
      item.BodyFormat = 1;
      item.Body = draft.Body;
    }
    else throw new InvalidOperationException();
    if (!valid() || (int)item.Recipients.Count != 0) throw new InvalidOperationException();
    item.Display(false);
  }

  internal static string? ReadMail(Surface active)
  {
    try
    {
      dynamic app = Running();
      dynamic window = app.ActiveExplorer();
      ((IOleWindow)(object)window).GetWindow(out nint hwnd);
      if (hwnd != active.Handle) return null;
      dynamic selection = window.Selection;
      if ((int)selection.Count != 1) return null;
      dynamic mail = selection[1];
      if ((int)mail.Class != 43 || !(bool)mail.Sent || (int)mail.Sensitivity != 0 || (int)mail.Permission != 0) return null;
      string body = mail.Body;
      return body.Length <= 4000 ? body : null;
    }
    catch { return null; }
  }
}
