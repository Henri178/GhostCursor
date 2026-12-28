using System.Collections.Immutable;

namespace GhostCursor;

// A reviewed snapshot, never a link to a workbook. Signed distances are
// fractions of the entire plot width, measured from the zero line.
internal sealed class ValuePlot
{
  internal sealed record Row(string Label,string Value,float Distance);
  internal sealed record Finding(string Caption,string Detail,string Join="   ")
  {
    internal string Line=>Caption+Join+Detail;
  }
  internal string Category { get; }
  internal float Origin { get; }
  internal ImmutableArray<Row> Rows { get; }
  internal ImmutableArray<Finding> Findings { get; }

  private ValuePlot(string category,float origin,ImmutableArray<Row> rows,ImmutableArray<Finding> findings) =>
    (Category,Origin,Rows,Findings)=(category,origin,rows,findings);

  // The two years use one scale. Draw deltas separately with room on
  // both sides of zero, including when every delta has the same sign.
  internal static SlidePage Series(Selection data,int series,Tool source,bool comparable)
  {
    int low=Enumerable.Range(0,data.Count).MinBy(i=>data.Values[i,series]);
    int high=Enumerable.Range(0,data.Count).MaxBy(i=>data.Values[i,series]);
    string Display(int i)=>data.Format(data.Values[i,series]);
    string At(int i)=>data.Labels[i]+"   "+Display(i);
    bool equal=data.Values[low,series]==data.Values[high,series];
    ImmutableArray<Finding> findings=equal?[]:[new("Minimum",At(low)),new("Maximum",At(high))];
    var page=new SlidePage(source,data.Keys[series],[..findings.Select(f=>f.Line),
      equal?$"Alle {data.Count} Werte   {Display(low)}":$"Basis   {data.Count} Zeilen"]);
    return !comparable ? page : page with {
      Plot=Make(data,page,findings,data.Values.Cast<double>(),r=>data.Values[r,series],Display,false) };
  }

  internal static ValuePlot? Changes(Selection data,SlidePage page,IEnumerable<Finding> findings,decimal[] changes,Func<decimal,string> display)=>
    Make(data,page,[..findings],changes.Select(x=>(double)x),r=>(double)changes[r],r=>display(changes[r]),true);

  private static ValuePlot? Make(Selection data,SlidePage page,ImmutableArray<Finding> findings,IEnumerable<double> domain,
    Func<int,double> numeric,Func<int,string> display,bool changes)
  {
    static bool Short(string s,int maximum)=>s.Length<=maximum && !s.Any(char.IsControl);
    if(data.Count is <2 or >6 || !Short(data.Category,32) || !Short(page.Heading,54) ||
      data.Labels.Any(s=>!Short(s,17)) || data.Labels.Distinct(StringComparer.OrdinalIgnoreCase).Count()!=data.Count ||
      page.Points.Any(s=>!Short(s,58)) || findings.Any(f=>!Short(f.Detail,34)))return null;
    var values=domain.ToArray();
    double limit=values.Max(Math.Abs);
    if(!double.IsFinite(limit) || limit<=0)return null;
    bool centered=changes || values.Min()<0 && values.Max()>0;
    double span=centered?2*limit:limit;
    // Do not inflate tiny non-zero bars to make them visible or use an
    // underflowed width as a false zero. Retain the textual summary.
    if(values.Any(v=>v!=0 && Math.Abs(v)/span<.006))return null;
    var rows=ImmutableArray.CreateBuilder<Row>(data.Count);
    for(int i=0;i<data.Count;i++)
    {
      string value=display(i);
      if(!Short(value,23))return null;
      rows.Add(new(data.Labels[i],value,(float)(numeric(i)/span)));
    }
    return new(data.Category,centered ? .5f : values.Max()>0 ? 0 : 1,rows.MoveToImmutable(),findings);
  }
}
