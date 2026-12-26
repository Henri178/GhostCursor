using System.Globalization;
using System.Text.RegularExpressions;

namespace GhostCursor;

internal enum Idea { Column, Line, Bar, Table, Points }

internal sealed record Selection(string[] Labels, string[] Keys, double[,] Values, bool Temporal, bool Percent, string Range)
{
  internal string Category { get; init; } = "Kategorie";
  internal int Count => Labels.Length;
  internal int Series => Keys.Length;
  internal bool Prose => Series == 0;
  internal string Title => Prose ? "Kernaussagen" : Series == 1 ? Keys[0] :
    Category=="Kategorie" ? "Vergleich" : Category+" im Vergleich";
  internal string Format(double value) => (Percent ? value * 100 : value)
      .ToString("G15", CultureInfo.GetCultureInfo("de-DE")) + (Percent ? " %" : "");
  internal bool Same(Selection other) => Range == other.Range && Category == other.Category && Percent == other.Percent && Temporal == other.Temporal &&
      Labels.SequenceEqual(other.Labels) && Keys.SequenceEqual(other.Keys) && Values.Cast<double>().SequenceEqual(other.Values.Cast<double>());

  internal static Selection? Read(object?[,] grid, string address, bool percentage = false, bool dates = false)
  {
    int rows = grid.GetLength(0), cols = grid.GetLength(1);
    if (rows < 1 || cols < 1 || rows > 41 || cols > (rows == 1 ? 40 : 6) || rows * cols < 2) return null;
    object? At(int i, int j) => grid[i + grid.GetLowerBound(0), j + grid.GetLowerBound(1)];
    static bool Num(object? v) => v is double n && double.IsFinite(n) && Math.Abs(n) <= 1e15;
    static string Label(object? v) => Convert.ToString(v, CultureInfo.GetCultureInfo("de-DE"))?.Trim() ?? "";
    if (rows == 1)
    {
      var vertical = new object?[cols, 1];
      for (int j = 0; j < cols; j++) vertical[j, 0] = At(0, j);
      return Read(vertical, address, percentage);
    }
    if (cols == 1 && Enumerable.Range(0, rows).All(i => At(i, 0) is string))
      return Bullets(Enumerable.Range(0, rows).Select(i => Label(At(i, 0))), address);
    int start = At(0, cols - 1) is string ? 1 : 0;
    int n = rows - start;
    if (n < 2 || n > 40) return null;
    bool years = cols > 1 && Enumerable.Range(start, n).All(i => At(i, 0) is double d && d >= 1900 && d <= 2150 && d == Math.Truncate(d)) &&
        Enumerable.Range(start, n).Select(i => (double)At(i, 0)!).Distinct().Count() == n;
    bool named = cols > 1 && (At(start, 0) is string || years || dates);
    int offset = named ? 1 : 0;
    int series = cols - offset;
    if (series > 5 || start == 1 && Enumerable.Range(offset, series).Any(j => At(0, j) is not string)) return null;
    var keys = Enumerable.Range(offset, series).Select(j => start == 1 ? Label(At(0, j)) : series == 1 ? "Werte" : "Reihe " + (j - offset + 1)).ToArray();
    if (keys.Any(k => k.Length is 0 or > 70) || keys.Distinct().Count() != series) return null;
    var labels = new string[n];
    var values = new double[n, series];
    for (int i = 0; i < n; i++)
    {
      object? item = At(i + start, 0);
      if (named && item is not string && !Num(item)) return null;
      labels[i] = !named ? (i + 1).ToString() : dates && item is double serial && serial >= 1 && serial < 2958465 ?
          DateTime.FromOADate(serial).ToString("dd.MM.yyyy") : Label(item);
      if (labels[i].Length is 0 or > 80) return null;
      for (int j = 0; j < series; j++)
      {
        object? cell = At(i + start, j + offset);
        if (!Num(cell)) return null;
        values[i, j] = (double)cell!;
      }
    }
    bool time = years || dates || labels.All(x => Regex.IsMatch(x, @"^(?:Q[1-4]|KW\s*\d+|20\d\d|Jan|Feb|Mär|Mrz|Mar|Apr|Mai|May|Jun|Jul|Aug|Sep|Okt|Oct|Nov|Dez|Dec|Mo[n]?|Di|Mi|Do|Fr|Sa|So)(?:\D.*)?$", RegexOptions.IgnoreCase));
    string category=named && start==1 && At(0,0) is string s ? s.Trim() : "";
    if(category.Length>70 || category.Any(char.IsControl))return null;
    return new(labels, keys, values, time, percentage, address) {Category=category.Length==0?"Kategorie":category};
  }

  internal static Selection? Bullets(IEnumerable<string> lines, string range)
  {
    var items = lines.Select(x => x.Trim(' ', '\t', '•', '–')).Where(x => x.Length != 0).ToArray();
    if (items.Length is < 2 or > 8 || items.Any(x => x.Length > 150) || items.Sum(x => x.Length) > 680) return null;
    return new(items, [], new double[items.Length, 0], false, false, range);
  }
}

// A local multinomial logistic classifier. The cold start set contains
// designed examples, not observations of users. Explicit choices provide
// online training within a session. No cell text or values enter the model.
internal sealed class Intent
{
  private readonly double[,] weights = new double[4, 6];
  private readonly record struct Example(bool Time, int Longest, int Rows, int Series, Idea Pick);
  private static readonly Example[] Examples = [
      new(false,4,3,1,Idea.Column),new(false,8,6,2,Idea.Column),
        new(false,10,5,1,Idea.Column),new(false,6,4,3,Idea.Column),
        new(false,6,9,1,Idea.Column),new(false,2,5,1,Idea.Column),
        new(false,3,8,2,Idea.Column),new(false,7,3,2,Idea.Column),
        new(false,14,4,1,Idea.Bar),new(false,18,8,2,Idea.Bar),
        new(false,25,5,1,Idea.Bar),new(false,27,13,1,Idea.Bar),
        new(false,17,7,3,Idea.Bar),new(false,9,15,2,Idea.Bar),
        new(false,4,20,1,Idea.Bar),new(false,32,8,2,Idea.Bar),
        new(true,2,4,1,Idea.Line),new(true,3,12,2,Idea.Line),
        new(true,9,30,1,Idea.Line),new(true,15,6,1,Idea.Line),
        new(true,4,8,3,Idea.Line),new(true,10,14,4,Idea.Line),
        new(true,5,3,2,Idea.Line),new(true,6,11,1,Idea.Line),
        new(true,4,12,5,Idea.Line),new(true,10,40,2,Idea.Line),
        new(false,8,8,5,Idea.Table),new(false,4,6,4,Idea.Table),
        new(false,28,5,5,Idea.Table),new(false,6,10,4,Idea.Table),
        new(false,10,7,4,Idea.Table),new(false,8,3,5,Idea.Table)
  ];
  internal Intent()
  {
    for (int epoch = 0; epoch < 110; epoch++)
      foreach (var e in Examples)
        Update(Features(e.Time, e.Longest, e.Rows, e.Series), e.Pick, 0.12);
  }
  private static double[] Features(bool time, int longest, int rows, int series) =>
      [1, time ? 1 : 0, Math.Min(1, longest / 22d), Math.Min(1, rows / 16d), series / 5d, series >= 4 ? 1 : 0];
  private static double[] Features(Selection x) => Features(x.Temporal, x.Labels.Max(s => s.Length), x.Count, x.Series);
  private double[] Scores(double[] features)
  {
    var scores = new double[4];
    for (int i = 0; i < 4; i++) for (int j = 0; j < features.Length; j++) scores[i] += weights[i, j] * features[j];
    return scores;
  }
  private void Update(double[] features, Idea chosen, double rate)
  {
    var z = Scores(features);
    double max = z.Max();
    var exp = z.Select(x => Math.Exp(x - max)).ToArray();
    double total = exp.Sum();
    for (int i = 0; i < 4; i++)
    {
      double diff = (i == (int)chosen ? 1 : 0) - exp[i] / total;
      for (int j = 0; j < features.Length; j++) weights[i, j] += rate * diff * features[j];
    }
  }
  internal Idea[] Rank(Selection x, bool toWord = false)
  {
    if (x.Prose) return [Idea.Points];
    if (toWord) return [Idea.Table];
    var scores = Scores(Features(x));
    return new[] { Idea.Column, Idea.Line, Idea.Bar, Idea.Table }
        .Where(i => i != Idea.Table || x.Count <= 11)
        .OrderByDescending(i => scores[(int)i]).ToArray();
  }
  internal void Learn(Selection x, Idea chosen)
  {
    if (!x.Prose && Rank(x).Contains(chosen)) Update(Features(x), chosen, 0.85);
  }
}
