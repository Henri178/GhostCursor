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
    if (text.Length > 4000) return null;
    var dates = Regex.Matches(text, @"\b(?:[0-9]{1,2}\.[0-9]{1,2}\.[0-9]{4}|[0-9]{4}-[0-9]{2}-[0-9]{2}|heute|morgen|übermorgen|montag|dienstag|mittwoch|donnerstag|freitag|samstag|sonntag)\b", opts);
    if (dates.Count != 1 ||
        Regex.IsMatch(text, @"\b(UTC|GMT|CET|CEST|MEZ|MESZ|EST|PST|abgesagt|cancelled|abgelehnt)\b|(?<=\d)(?:\+\d\d:?\d\d|-\d{4}|-\d\d:\d\d(?!\s*Uhr\b))", opts)) return null;
    // Remove the date before parsing times. A range is a single expression,
    // including the first hour even when only the end carries the word Uhr.
    var datePrefix=Regex.Replace(text[..dates[0].Index],@"\bam\s+$","",opts);
    var rest=datePrefix+" "+text[(dates[0].Index+dates[0].Length)..];
    const string from = @"(?:(?<first>[0-9]{1,2})(?:[:.](?<firstMinute>[0-9]{2}))?(?:\s*Uhr)?\s*(?:bis|[-–—])\s*)?";
    const string last = @"(?<last>[0-9]{1,2})(?::(?<lastMinute>[0-9]{2})(?:\s*Uhr)?|(?:\.(?<lastMinute>[0-9]{2}))?\s*Uhr)";
    var times = Regex.Matches(rest,@"(?<![\w:.,])"+from+last+@"\b(?![:.]\d)",opts);
    if(times.Count!=1)return null;
    var time=times[0];
    var before=rest[..time.Index];
    var after=rest[(time.Index+time.Length)..];
    if(Regex.IsMatch(before,@"[-–—/]\s*$",opts) ||
       Regex.IsMatch(after,@"^\s*(?:\(?[ap]\.?\s?m\b|[-–—/]\s*\d|[+-]\d\d:?\d\d)",opts))return null;
    static int Clock(GroupCollection groups,string key)
    {
      int h=int.Parse(groups[key].Value,CultureInfo.InvariantCulture);
      int m=groups[key+"Minute"].Success?int.Parse(groups[key+"Minute"].Value,CultureInfo.InvariantCulture):0;
      return h>23 || m>59 ? -1 : 60*h+m;
    }
    int end=Clock(time.Groups,"last");
    bool window=time.Groups["first"].Success;
    int begin=window ? Clock(time.Groups,"first") : end;
    if(begin<0 || end<0 || window && end<=begin)return null;
    if (Duration(before + " # " + after, window ? end - begin : null) is not int minutes) return null;
    string day = dates[0].Value.ToLowerInvariant();
    var days = new[] { "sonntag", "montag", "dienstag", "mittwoch", "donnerstag", "freitag", "samstag" };
    DateTime date;
    int index = Array.IndexOf(days, day);
    if (index >= 0) date = now.Date.AddDays((index - (int)now.DayOfWeek + 7) % 7);
    else if (day is "heute" or "morgen" or "übermorgen")
      date = now.Date.AddDays(day == "heute" ? 0 : day == "morgen" ? 1 : 2);
    else if (!DateTime.TryParseExact(day, ["d.M.yyyy", "yyyy-MM-dd"], CultureInfo.InvariantCulture, DateTimeStyles.None, out date)) return null;
    var start=DateTime.SpecifyKind(date.AddMinutes(begin),DateTimeKind.Unspecified);
    if(start<=now || start>now.AddYears(2) || minutes is < 5 or > 480 || begin+minutes>=1440)return null;
    var zone = TimeZoneInfo.Local;
    for (int i = 0; i <= minutes; i++)
      if (zone.IsInvalidTime(start.AddMinutes(i)) || zone.IsAmbiguousTime(start.AddMinutes(i))) return null;
    return new(start, minutes);
  }

  // Only an absent duration can default to 30 minutes. An unknown quantity
  // or a second unit needs clarification, even with an explicit end time.
  private static int? Duration(string context, int? range)
  {
    const RegexOptions opts = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    if (Regex.IsMatch(context, @"\b(?:oder|alternativ|wahlweise|zwischen|bis|Uhr)\b|\d\s*h\b|\d\s*[-–—/]\s*\d", opts))
      return null;
    var units = Regex.Matches(context, @"(?<![\p{L}_])(?:min(?:uten?)?|std|stunden?)\b", opts);
    if (units.Count == 0) return range ?? 30;
    if (units.Count != 1) return null;
    var unit = units[0];
    var count = Regex.Match(context[..unit.Index], @"\b([0-9]{1,4}|\p{L}+)\s*$", opts);
    if (!count.Success || count.Index > 0 && "+-−.,".Contains(context[count.Index - 1])) return null;
    bool hours = !unit.Value.StartsWith("m", StringComparison.OrdinalIgnoreCase);
    string word = count.Groups[1].Value.ToLowerInvariant();
    int minutes = word switch
    {
      "halbe" when hours => 30,
      "anderthalb" or "eineinhalb" when hours => 90,
      "zehn" when !hours => 10,
      "fünfzehn" when !hours => 15,
      "zwanzig" when !hours => 20,
      "dreißig" when !hours => 30,
      "fünfundvierzig" when !hours => 45,
      "sechzig" when !hours => 60,
      _ => (hours ? 60 : 1) * (word switch
      {
        "eine" => 1, "zwei" => 2, "drei" => 3, "vier" => 4,
        "fünf" => 5, "sechs" => 6, "sieben" => 7, "acht" => 8,
        _ => int.TryParse(word, NumberStyles.None, CultureInfo.InvariantCulture, out int n) ? n : 0
      })
    };
    return range.HasValue && range != minutes ? null : minutes;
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
    bool calendar=draft.Kind==TaskKind.Calendar && draft.Meeting is { } time && time.Start>DateTime.Now;
    if(!calendar && (draft.Kind is not (TaskKind.Reply or TaskKind.Combine) ||
       !Drafts.Allowed(draft.Body) || string.IsNullOrWhiteSpace(draft.Body)))
      throw new InvalidOperationException();
    dynamic item=app.CreateItem(calendar?1:0);
    // CreateItem and subsequent COM getters may run add-ins. Recheck
    // consent after each trip and never populate an already addressed item.
    void Check(bool empty)
    {
      if(!valid() ||
         empty && (!string.IsNullOrEmpty((string?)item.Body) || !string.IsNullOrEmpty((string?)item.Subject)) ||
         (int)item.Attachments.Count!=0 || (int)item.Recipients.Count!=0 || !valid())
        throw new InvalidOperationException();
    }
    Check(true);
    if(calendar)
    {
      var meeting=draft.Meeting!;
      item.Subject="Terminvorschlag";
      Check(false);
      item.Start=meeting.Start;
      Check(false);
      item.Duration=meeting.Minutes;
      Check(false);
      item.BusyStatus=1;
      if((DateTime)item.Start!=meeting.Start || (int)item.Duration!=meeting.Minutes ||
        (int)item.BusyStatus!=1 || (string)item.Subject!="Terminvorschlag")throw new InvalidOperationException();
    }
    else
    {
      item.BodyFormat=1;
      Check(true);
      item.Body=draft.Body;
      if((int)item.BodyFormat!=1 || !string.IsNullOrEmpty((string?)item.Subject) ||
        ((string)item.Body).ReplaceLineEndings("\n")!=draft.Body.ReplaceLineEndings("\n"))
        throw new InvalidOperationException();
    }
    Check(false);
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
