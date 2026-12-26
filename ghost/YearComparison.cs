using System.Globalization;
using System.Text.RegularExpressions;

namespace GhostCursor;

// Compare like-for-like annual series. Never compute a relative growth rate
// from rounded source data or interpret a change in share as relative growth.
internal static class YearComparison
{
  private static readonly Regex Header=new(
    @"^(?<year>19\d\d|20\d\d|21\d\d)(?:\s*(?:·|/|–|-)\s*(?<unit>[^()]+?))?(?:\s*\((?:vorläufig|endgültig|provisional|final)\))?$",
    RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

  internal static SlidePage? Describe(Selection data,Tool tool)
  {
    if(data.Series!=2 || data.Labels.Distinct(StringComparer.OrdinalIgnoreCase).Count()!=data.Count) return null;
    var a=Header.Match(data.Keys[0]);
    var b=Header.Match(data.Keys[1]);
    if(!a.Success || !b.Success || int.Parse(b.Groups["year"].Value)!=int.Parse(a.Groups["year"].Value)+1) return null;
    var unit=a.Groups["unit"].Value.Trim();
    if(unit!=b.Groups["unit"].Value.Trim() || unit.Any(char.IsDigit) ||
       unit.Contains('%') && !data.Percent) return null;
    string suffix=data.Percent?" Prozentpunkte":unit.Length==0?"":" "+unit;
    var changes=new List<(string Label,decimal Delta)>();
    for(int r=0;r<data.Count;r++)
    {
      decimal from=(decimal)data.Values[r,0], to=(decimal)data.Values[r,1];
      if((from==0 && data.Values[r,0]!=0)||(to==0 && data.Values[r,1]!=0))return null;
      var delta=(to-from)*(data.Percent?100:1);
      if(decimal.Round(delta,6)!=delta || (delta==0 && data.Values[r,0]!=data.Values[r,1]))return null;
      changes.Add((data.Labels[r],delta));
    }
    List<string> points=[];
    void Add(string name,decimal change)
    {
      var labels=changes.Where(x=>x.Delta==change).Select(x=>x.Label).ToArray();
      string number=change.ToString("+0.0#####;-0.0#####;0.0",CultureInfo.GetCultureInfo("de-DE"));
      points.Add($"{name} · {string.Join(", ",labels)}   {number}{suffix}");
    }
    if(changes.Max(c=>c.Delta)>0)Add("Größter Zuwachs",changes.Max(c=>c.Delta));
    if(changes.Min(c=>c.Delta)<0)Add("Größter Rückgang",changes.Min(c=>c.Delta));
    if(points.Count==0)points.Add("Alle ausgewählten Werte sind unverändert.");
    if(points.Any(line=>line.Length>170))return null;
    points.Add($"Differenzen aus den Werten der {data.Count} ausgewählten Zeilen.");
    return new(tool,data.Keys[0]+" → "+data.Keys[1],points.ToArray());
  }
}
