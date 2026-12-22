using System.Text.RegularExpressions;

namespace GhostCursor;

// Stable enum values are used as anonymous categories in the learning file.
internal enum Topic { General, Error, Appointment, Assignment, Research, Pictures, Documents, Question, Presentation, Correspondence }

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

  internal static Draft? Combine(Sample previous, Sample current, DateTime now)
  {
    static bool Eligible(Sample sample) => sample.Source.Tool is Tool.Browser or Tool.Word or Tool.Notes
      && sample.Paths == null && Drafts.Allowed(sample.Text);
    if (!Eligible(previous) || !Eligible(current) || previous.Source.Tool == current.Source.Tool ||
        previous.Text.Contains(current.Text, StringComparison.OrdinalIgnoreCase) ||
        current.Text.Contains(previous.Text, StringComparison.OrdinalIgnoreCase) ||
        Terms(previous.Text).Intersect(Terms(current.Text),StringComparer.OrdinalIgnoreCase).Take(2).Count() < 2)
      return null;

    string Extract(Sample sample)
    {
      var text = Drafts.Build(sample, now, null).FirstOrDefault(d => d.Kind == TaskKind.Slides)?.Body;
      var points = string.Join("\n", (text ?? sample.Text).Split('\n').Take(3));
      return Flow.Name(sample.Source.Tool) + "\n" + Drafts.Short(points, 440);
    }
    return new(TaskKind.Combine, "Zwei Quellen zusammenführen", Extract(previous) + "\n\n" + Extract(current));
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
