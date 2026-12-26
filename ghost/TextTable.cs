using System.Globalization;
using System.Text.RegularExpressions;

namespace GhostCursor;

// Accept a rectangular, self-contained selection. Never infer units or
// silently skip an unparseable row, a footnote, or a second table.
internal static class TextTable
{
  private static readonly Regex Number = new(@"^(?<n>-?(?:0|[1-9]\d{0,10})(?:[.,]\d{1,2})?)\s*(?<percent>%)?$");
  private static readonly Regex Divider = new(@"^:?-{3,}:?$");
  private static bool Label(string s) => s.Length is >= 1 and <= 70 &&
    !"=+-@'".Contains(s[0]) && !s.Any(char.IsControl) && !s.Contains('|');

  // Keep the privacy boundary even for a rejected table or a text-only target.
  internal static bool LooksLikeTable(string text) =>
    (text.Contains('\n') || text.Contains('\r')) &&
    (text.Contains('\t') || text.Contains('|') && text.Contains("---"));

  internal static Selection? Read(Sample input)
  {
    if (input.Paths != null || input.Source.Tool is Tool.Code or Tool.Mail ||
        !LooksLikeTable(input.Text) || !Drafts.Allowed(input.Text)) return null;
    var lines = input.Text.Trim(' ','\r','\n').ReplaceLineEndings("\n").Split('\n');
    bool markdown = !input.Text.Contains('\t');
    if (lines.Length is < 3 or > 13 || markdown && lines.Length < 4) return null;
    string[] Cells(string line)
    {
      if (!markdown) return line.Split('\t',StringSplitOptions.TrimEntries);
      line=line.Trim();
      if (line.StartsWith('|')) line=line[1..];
      if (line.EndsWith('|')) line=line[..^1];
      return line.Split('|',StringSplitOptions.TrimEntries);
    }
    var header = Cells(lines[0]);
    if (header.Length is < 2 or > 6 || !header.All(Label) ||
        header.Distinct(StringComparer.OrdinalIgnoreCase).Count()!=header.Length) return null;
    if (markdown)
    {
      var separator=Cells(lines[1]);
      if (separator.Length!=header.Length || !separator.All(s=>Divider.IsMatch(s))) return null;
    }
    int start = markdown ? 2 : 1, n = lines.Length-start;
    if (n is < 2 or > 11) return null;
    var cells = new object[n+1,header.Length];
    for (int j=0;j<header.Length;j++) cells[0,j]=header[j];
    var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    bool? percentage=null;
    char? decimalMark=null;
    for (int i=0;i<n;i++)
    {
      var row=Cells(lines[start+i]);
      if (row.Length!=header.Length || !Label(row[0]) || !keys.Add(row[0])) return null;
      cells[i+1,0]=row[0];
      for (int j=1;j<row.Length;j++)
      {
        var m=Number.Match(row[j]);
        if (!m.Success) return null;
        bool pct=m.Groups["percent"].Success;
        percentage ??= pct;
        if (percentage!=pct) return null;
        var literal=m.Groups["n"].Value;
        int pos=literal.IndexOfAny([',','.']);
        if (pos>=0)
        {
          decimalMark ??= literal[pos];
          if (decimalMark!=literal[pos]) return null;
        }
        if (!double.TryParse(literal.Replace(',','.'),NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
            CultureInfo.InvariantCulture,out double value)) return null;
        cells[i+1,j]=pct ? value/100 : value;
      }
    }
    var data=Selection.Read(cells,"Textauswahl",percentage==true);
    return data==null ? null : data with { Category=header[0] };
  }

  internal static Draft[] Prepare(Sample sample, Selection data, Intent model)
  {
    var options = model.Rank(data).Select(idea => new Draft(Preferences.ChartKind(idea),
      data.Title, sample.Text, Grid:data, Format:idea));
    return [..options, new(TaskKind.Notes, "Originaltext",sample.Text)];
  }
}
