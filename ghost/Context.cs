using System.Text.RegularExpressions;

namespace GhostCursor;

// Stable enum values are used as anonymous categories in the learning file.
internal enum Topic { General, Error, Appointment, Assignment, Research, Pictures, Documents, Question, Presentation, Correspondence,
  TimeSeries, Categories, MultiTimeSeries, MultiCategories }

internal static class Context
{
  internal static Topic Classify(Sample input, Draft[] options)
  {
    if (input.Paths != null) return options.Any(d => d.Manifest != null) ? Topic.Pictures : Topic.Documents;
    if (options.Any(d => d.Kind == TaskKind.Fix)) return Topic.Error;
    if (options.Any(d => d.Meeting != null)) return Topic.Appointment;
    if (input.Hint == TaskKind.Slides) return Topic.Presentation;
    if (input.Hint == TaskKind.Reply) return Topic.Correspondence;
    if (options.Any(d => d.Kind == TaskKind.Tasks)) return Topic.Assignment;
    if (input.Text.Contains('?')) return Topic.Question;
    return options.Any(d => d.Kind == TaskKind.Brief) ? Topic.Research : Topic.General;
  }

  private static readonly HashSet<string> Common = new(StringComparer.OrdinalIgnoreCase)
  {
    "bitte","prüfen","heute","morgen","aufgabe","aufgaben","sollen","müssen","werden","dieser",
    "diese","dieses","haben","wurde","sowie","vielen","danke","bereits","dabei","einen","einem",
    "unser","unsere","ihnen","nicht","durch","unter","montag","dienstag","mittwoch","donnerstag",
    "freitag","please","thanks","should","their","about","would","which","there","these","today"
  };

  private static IEnumerable<string> Terms(string body) =>
    Regex.Matches(body, @"\b[\p{L}][\p{L}\d-]{4,}\b").Select(m => m.Value).Where(t => !Common.Contains(t));

  internal static bool Related(Sample previous, Sample current, bool followUp = false)
  {
    static bool Eligible(Sample sample) => sample.Source.Tool is Tool.Browser or Tool.Word or Tool.Notes or Tool.Opensky
      && sample.Paths == null && Drafts.Allowed(sample.Text) && !TextTable.LooksLikeTable(sample.Text);
    return Eligible(previous) && Eligible(current) && (followUp || previous.Source != current.Source) &&
      (followUp || !previous.Text.Contains(current.Text, StringComparison.OrdinalIgnoreCase) &&
       !current.Text.Contains(previous.Text, StringComparison.OrdinalIgnoreCase)) &&
      Terms(previous.Text).Intersect(Terms(current.Text),StringComparer.OrdinalIgnoreCase).Take(2).Count() == 2;
  }

  internal static Draft? Combine(Sample previous, Sample current, DateTime now) =>
    Related(previous,current) ? Compose([previous,current],Tool.Word,Design.Default,now) : null;

  // Keep the summary traceable. Select distinct evidence from each source,
  // preferring a concrete fact or request to a shared opening sentence.
  internal static Draft Compose(Sample[] sources, Tool target, Design design, DateTime now)
  {
    var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    var parts = new List<string>();
    foreach (var s in sources)
    {
      var lines = (Drafts.Build(s,now,null).FirstOrDefault(d => d.Kind == TaskKind.Slides)?.Body ?? s.Text)
        .Split('\n').Select(x => x.Trim('•',' ')).Where(x => !used.Contains(x))
        .OrderByDescending(x => x.Any(char.IsDigit) || Regex.IsMatch(x,@"\b(bitte|bis|muss|please)\b",RegexOptions.IgnoreCase))
        .ToArray();
      string selected = lines.FirstOrDefault() ?? Drafts.Short(s.Text.ReplaceLineEndings(" "),136);
      used.Add(selected);
      parts.Add(target switch
      {
        Tool.Slides or Tool.Mail or Tool.Chat => "• " + selected,
        _ => Flow.Name(s.Source.Tool) + "\n" + selected
      });
    }
    var body = string.Join(target is Tool.Slides or Tool.Mail or Tool.Chat ? "\n" : "\n\n", parts);
    var title = target switch
    {
      Tool.Slides => "Folie aus " + sources.Length + " Quellen",
      Tool.Mail => "Mail aus " + sources.Length + " Quellen",
      Tool.Chat => "Nachricht aus " + sources.Length + " Quellen",
      Tool.Notebook => "Notiz aus " + sources.Length + " Quellen",
      _ => sources.Length + " Quellen zusammenführen"
    };
    return new(TaskKind.Combine,title,target == Tool.Mail ? design.Mail(body) : body);
  }
}


internal sealed class Feedback
{
  internal int First { get; private set; }
  internal int Changed { get; private set; }
  internal int Skipped { get; private set; }
  internal int Total => First + Changed + Skipped;
  internal void Record(bool accepted, bool top)
  {
    if (!accepted) Skipped++;
    else if (top) First++;
    else Changed++;
  }
  internal string Summary => $"Text & Dateien · {First} erste Wahl · {Changed} andere Wahl · {Skipped} verworfen";
}
