using System.Globalization;

namespace GhostCursor;

// One immutable, formula-free projection for both the review and the single
// Excel assignment. No source ranges or cells are consulted after capture.
internal sealed class ExcelTable
{
  private readonly object[,] values;
  private readonly string[,] display;
  private readonly bool percent;
  internal int Rows=>values.GetLength(0);
  internal int Columns=>values.GetLength(1);
  internal string Body { get; }
  internal string At(int row,int column)=>display[row,column];
  internal static ExcelTable Prepare(Selection grid)=>new(grid);

  private ExcelTable(Selection grid)
  {
    if(grid.Count is <2 or >40 || grid.Series is <1 or >5 ||
       grid.Values.GetLength(0)!=grid.Count || grid.Values.GetLength(1)!=grid.Series)
      throw new InvalidOperationException();
    percent=grid.Percent;
    values=new object[grid.Count+1,grid.Series+1];
    display=new string[Rows,Columns];
    void Label(int row,int col,string text)
    {
      if(string.IsNullOrWhiteSpace(text) || text.Length>80 || "=+-@'".Contains(text.TrimStart()[0]) ||
         text.Any(c=>char.IsControl(c) || char.GetUnicodeCategory(c)==UnicodeCategory.Format ||
           c is '\u2028' or '\u2029'))throw new InvalidOperationException();
      values[row,col]=display[row,col]=text;
    }
    Label(0,0,grid.Category);
    for(int col=1;col<Columns;col++)Label(0,col,grid.Keys[col-1]);
    for(int row=1;row<Rows;row++)
    {
      Label(row,0,grid.Labels[row-1]);
      for(int col=1;col<Columns;col++)
      {
        double n=grid.Values[row-1,col-1];
        if(!double.IsFinite(n) || Math.Abs(n)>1e15 || Math.Abs(n) is >0 and <2.2250738585072014E-308)
          throw new InvalidOperationException();
        // Keep only the 15 significant digits actually shown in the review.
        n=double.Parse(n.ToString("G15",CultureInfo.InvariantCulture),CultureInfo.InvariantCulture);
        values[row,col]=n;
        display[row,col]=grid.Format(n);
      }
    }
    Body=string.Join('\n',Enumerable.Range(0,Rows).Select(row=>
      string.Join('\t',Enumerable.Range(0,Columns).Select(col=>At(row,col)))));
    if(!Drafts.Allowed(Body))throw new InvalidOperationException();
  }

  internal object[,] Cells()
  {
    var copy=(object[,])values.Clone();
    for(int row=0;row<Rows;row++)
      for(int col=0;col<Columns;col++)
        if(values[row,col] is string text)copy[row,col]="'"+text;
    return copy;
  }

  internal bool NumberFormat(string? format,string separator=".")
  {
    if(!percent)return format is "General" or "Standard";
    if(format==null || separator is not ("." or ","))return false;
    int places=format=="0%"?0:-1;
    for(int count=1;count<=4;count++)
      if(format=="0"+separator+new string('0',count)+"%")places=count;
    return places>=0 && values.OfType<double>().All(n=>
      (n*100).ToString("G15",CultureInfo.InvariantCulture)==
      Math.Round(n*100,places).ToString("G15",CultureInfo.InvariantCulture));
  }

  internal bool Matches(object? actual)=>Compare(actual,false);
  internal bool Empty(object? actual)=>Compare(actual,true);
  private bool Compare(object? actual,bool empty)
  {
    if(actual is not object[,] cells || cells.GetLength(0)!=Rows || cells.GetLength(1)!=Columns)return false;
    for(int row=0;row<Rows;row++)
      for(int col=0;col<Columns;col++)
        if(!Equals(cells[row+cells.GetLowerBound(0),col+cells.GetLowerBound(1)],empty?null:values[row,col]))
          return false;
    return true;
  }
}
