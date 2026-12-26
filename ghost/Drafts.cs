using System.IO;
using System.Text.RegularExpressions;

namespace GhostCursor;

internal static class Drafts
{
  private static readonly Regex Action = new(@"\b(todo|bitte|muss|müssen|aufgaben?|offene punkte|nächste schritte|next steps|bis zum|deadline|prüfen|erledigen|abgeben|klären|please|action item)\b", RegexOptions.IgnoreCase);
  private static readonly Regex Secret = new(@"password|passwort|api[ _-]?key|access[ _-]?token|bearer\s|private key|github_pat_[a-z0-9_]{20,}|gh[pousr]_[a-z0-9]{20,}|AIza[a-zA-Z0-9_-]{30,}|(?:refresh[ _-]?token|client[ _-]?secret|auth[ _-]?token|session[ _-]?token)\b|sk-[a-zA-Z0-9_-]{14,}|\b(?:\d[ -]?){15,19}\b|[\u202A-\u202E\u2066-\u2069]", RegexOptions.IgnoreCase);
  internal static bool Allowed(string text) => text.Length is >= 8 and <= 4000 &&
    !Secret.IsMatch(text) && !text.Any(c => char.IsControl(c) && c is not '\n' and not '\r' and not '\t');
  internal static string Short(string text, int limit) => text.Length <= limit ? text : text[..(limit - 1)].TrimEnd() + "…";

  // Only from a previously validated text selection. Keep the requested format
  // separate from the user's project defaults, even when they conflict.
  internal static Draft ForDestination(Sample input, Tool target, Design design)
  {
    if (!Allowed(input.Text) || input.Paths != null) throw new InvalidOperationException();
    var lines = Regex.Split(input.Text.Trim(), @"[\r\n]+|(?<=[!?])\s+|(?<=\D\.)\s+(?=\p{Lu})")
      .Where(x=>x.Trim().Length>0).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    if (lines.Length == 0) throw new InvalidOperationException();
    if (target == Tool.Chat)
    {
      var priorities = lines.Where(x=>Action.IsMatch(x) || x.EndsWith('?'));
      var message = new[] { lines[0] }.Concat(priorities).Concat(lines).Distinct().Take(3);
      return new(TaskKind.Message,"Kurze Nachricht",Short(string.Join("\n",message),480));
    }
    if (target != Tool.Canvas) throw new InvalidOperationException();
    string Find(string pattern) => string.Join(" · ",Regex.Matches(input.Text, pattern,RegexOptions.IgnoreCase)
      .Select(m=>m.Value).Distinct(StringComparer.OrdinalIgnoreCase).Take(4));
    var format = Find(@"\b(?:\d{2,5}\s*[×x]\s*\d{2,5}(?:\s*(?:px|mm|cm))?|(?:16:9|9:16|4:5|1:1)|A[0-6])\b");
    var ink = Find(@"(?<!\w)#(?:[0-9a-f]{6}|[0-9a-f]{3})\b");
    List<string> parts = [Short(lines[0],160)];
    if (format.Length>0) parts.Add("Format   " + format);
    if (ink.Length>0) parts.Add("Farben im Text   " + ink);
    parts.Add($"Projektstil   {design.Name} · {design.Font} · {design.Accent}");
    parts.AddRange(lines.Skip(1).Where(x=>Action.IsMatch(x)).Take(design.Points).Select(x=>"☐ "+Short(x,160)));
    return new(TaskKind.Creative,"Designbriefing",string.Join("\n\n",parts));
  }

  // A German date like “8. Mai” must survive sentence extraction intact.
  internal static string[] Sentences(string text) => Regex.Split(text,
      @"(?:[\r\n]+|(?<=[.!?])(?!(?<=\d\.)[ \t]+(?:Januar|Februar|März|April|Mai|Juni|Juli|August|September|Oktober|November|Dezember)\b)[ \t]+(?=\p{Lu}))")
      .Select(s => Regex.Replace(s.Trim(' ', '\t', '•'), @"\s+", " ")).Where(s => s.Length >= 4)
      .Distinct(StringComparer.OrdinalIgnoreCase).Take(64).ToArray();

  internal static Draft[] Build(Sample input, DateTime now, Func<Slot, Slot>? calendar, Design? design = null)
  {
    var style = design ?? Design.Default;
    if (input.Paths != null) return Files(input.Paths);
    if (!Allowed(input.Text)) return [];
    var source = input.Source.Tool;
    var lines = Sentences(input.Text);
    if (lines.Length == 0) return [];
    var result = new List<Draft>();
    var key = MainPoints(lines,style.Points);
    var points = string.Join("\n", key.Select(s => "• " + Short(s, 136)));
    if (source != Tool.Code && Slot.Parse(input.Text, now) is { } time)
    {
      var checkedTime = calendar?.Invoke(time) ?? time;
      result.Add(new(TaskKind.Calendar, "Terminvorschlag", checkedTime.Description, checkedTime));
    }
    var tasks = lines.Where(s => Action.IsMatch(s) || Regex.IsMatch(s, @"^(?:[-*]\s*)?(?:\[ \]|☐)\s+"))
      .Where(s => !Regex.IsMatch(s, @"^(?:[-*]\s*)?(?:\[[xX]\]|☑|✅)"))
      .Select(s => Regex.Replace(s, @"^(?:[-*]\s*)?(?:\[ \]|☐)\s+", "")).Take(7).ToArray();
    if (tasks.Length > 0) result.Add(new(TaskKind.Tasks, "Offene Aufgaben",
        string.Join("\n\n", tasks.Select(s => "☐ " + Short(s, 240)))));
    if (Diagnose(input.Text) is { } fix) result.Add(fix);
    if (source == Tool.Code && result.Count == 0)
    {
      var symbols = Regex.Matches(input.Text, @"\b(?:def|class|function|interface|const|record|void)\s+([a-zA-Z_]\w*)")
        .Select(m => m.Groups[1].Value).Distinct().Take(5).ToArray();
      if (symbols.Length > 0) result.Add(new(TaskKind.Tasks, "Testfälle vorbereiten",
        string.Join("\n\n", symbols.Select(s => $"{s}\n☐ Normalfall\n☐ Leere Eingabe\n☐ Fehlerpfad"))));
    }
    if (source != Tool.Code)
    {
      if (lines.Length >= 2 || input.Text.Length > 140)
        result.Add(new(TaskKind.Brief, "Kurzfassung", points));
      result.Add(new(TaskKind.Slides, "Folie mit Stichpunkten", points));
      var polished = Regex.Replace(input.Text.Trim(), @"[ \t]+", " ");
      polished = Regex.Replace(polished, @"[ \t]+([,;.!?])", "$1");
      polished = Regex.Replace(polished, @"\b(\p{L}{3,})[ \t]+\1\b", "$1", RegexOptions.IgnoreCase);
      if (polished != input.Text.Trim()) result.Add(new(TaskKind.Polish, "Text bereinigen", polished));
      var topic = tasks.FirstOrDefault() ?? key[0];
      var request = lines.FirstOrDefault(x => x.EndsWith('?'));
      string message = source == Tool.Mail
        ? $"{style.Greet}\n\nvielen Dank für die Nachricht. Im Mittelpunkt steht dieser Punkt.\n\n„{Short(request ?? topic, 180)}“\n\n{style.Sign}"
        : style.Mail(points);
      result.Add(new(TaskKind.Reply, source == Tool.Mail ? "Antwortentwurf" : "Mailentwurf", message));
    }
    result.Add(new(TaskKind.Notes, "Notiz", input.Text.Trim()));
    return result.ToArray();
  }

  // Extract complete sentences in source order using frequency, position and concrete evidence.
  internal static string[] MainPoints(string[] lines, int limit)
  {
    var words = lines.Select(x => Regex.Matches(x.ToLowerInvariant(), @"\p{L}{5,}")
      .Select(m => m.Value).Distinct().ToArray()).ToArray();
    var freq = words.SelectMany(s => s).GroupBy(x => x).ToDictionary(g => g.Key, g => g.Count());
    return lines.Select((s, i) => (s, i, score:
      (i == 0 ? 1.5 : 0) + (s.Any(char.IsDigit) ? 1 : 0) + (Action.IsMatch(s) ? 1 : 0) +
      words[i].Sum(w => Math.Log(freq[w])) / Math.Sqrt(words[i].Length + 1)))
      .OrderByDescending(x => x.score).Take(Math.Min(limit, (lines.Length + 3) / 2))
      .OrderBy(x => x.i).Select(x => x.s).ToArray();
  }

  private static Draft? Diagnose(string message)
  {
    var rules = new (string Pattern, string Hint)[]
    {
      (@"ModuleNotFoundError|No module named", "Prüfe in VS Code den ausgewählten Python-Interpreter. Vergleiche den Modulnamen mit den Projektabhängigkeiten und der aktiven Umgebung."),
      (@"Cannot read propert|NullReferenceException|NoneType.+attribute|CS8602", "Prüfe vor dem ersten Zugriff, ob das Objekt existiert. Ergänze einen Test für fehlende Daten und behandle diesen Fall vor dem Zugriff."),
      (@"TS2322|CS0029|TypeError", "Vergleiche den tatsächlichen Typ mit dem erwarteten Typ. Prüfe Rückgabewerte und optionale Felder an der Zuweisung."),
      (@"ENOENT|FileNotFoundError", "Vergleiche Arbeitsverzeichnis und relativen Pfad. Prüfe Großschreibung, Endung und den Startordner der Debug-Konfiguration."),
      (@"SyntaxError|CS1002|TS1005", "Prüfe die Zeile vor der markierten Stelle auf fehlende Klammern, Anführungszeichen oder Abschlusszeichen."),
      (@"NameError|ReferenceError|CS0103|TS2304", "Prüfe Schreibweise, Import und Gültigkeitsbereich des gemeldeten Namens."),
      (@"IndexError|IndexOutOfRangeException", "Prüfe die Länge vor dem Zugriff. Teste eine leere Liste und den letzten gültigen Index.")
    };
    foreach (var (pattern, hint) in rules)
    {
      var match = Regex.Match(message, pattern, RegexOptions.IgnoreCase);
      if (match.Success) return new(TaskKind.Fix, "Fehler eingrenzen", Short(match.Value, 60) + "\n\n" + hint);
    }
    return null;
  }

  internal static bool LocalAsset(string path) => path.Length >= 4 && path.Length <= 500 && char.IsAsciiLetter(path[0]) &&
    path[1] == ':' && path[2] == '\\' && path.Skip(2).All(c => !char.IsControl(c) && c != ':') &&
    Path.GetExtension(path).ToLowerInvariant() is ".png" or ".jpg" or ".jpeg" or ".tif" or ".tiff";

  private static Draft[] Files(string[] paths)
  {
    if (paths.Length is < 1 or > 40 || paths.Any(p => string.IsNullOrWhiteSpace(p) || p.Any(char.IsControl))) return [];
    var names = paths.Select(p => Path.GetFileName(p)!).OrderBy(s => s, StringComparer.OrdinalIgnoreCase).ToArray();
    var groups = names.GroupBy(n => Path.GetExtension(n).ToLowerInvariant() switch
    {
      ".png" or ".jpg" or ".jpeg" or ".webp" or ".tiff" or ".tif" => "Bilder",
      ".blend" or ".psd" or ".ai" or ".svg" or ".fig" => "Quelldateien",
      ".mov" or ".mp4" or ".wav" or ".mp3" => "Medien",
      ".pdf" or ".docx" or ".pptx" or ".xlsx" or ".txt" => "Dokumente",
      _ => "Weitere Dateien"
    });
    string plan = string.Join("\n\n", groups.Select(g => $"{g.Key}  ·  {g.Count()}\n" + string.Join("\n", g.Select(n => "  " + n))));
    var result = new List<Draft>();
    if (paths.Length > 1) result.Add(new(TaskKind.Organize, "Ordnerstruktur", plan));
    result.Add(new(TaskKind.Reply, "Dateiübersicht", "Hallo,\n\nhier ist die Übersicht der ausgewählten Dateien.\n\n" + plan + "\n\nViele Grüße"));
    result.Add(new(TaskKind.Slides, "Dateiübersicht", string.Join("\n", groups.Select(g => $"• {g.Key} · {g.Count()}"))));
    string[] images = paths.Where(LocalAsset).OrderBy(s => s, StringComparer.OrdinalIgnoreCase).ToArray();
    if (images.Length > 0)
    {
      var manifest = string.Join("\n", images);
      var list = string.Join("\n", images.Select((p, i) => $"{i + 1:00}  {Path.GetFileName(p)}"));
      result.Add(new(TaskKind.Render, "Blender · Bildreferenzen", "Neue Sammlung mit Bildreferenzen\n\n" + list, Manifest: manifest));
      result.Add(new(TaskKind.Layers, "Photoshop · Ebenen", "Neues Dokument mit Bildebenen\n\n" + list, Manifest: manifest));
    }
    return result.ToArray();
  }
}
