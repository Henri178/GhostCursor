using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace GhostCursor;

internal record OfficeWindow(nint Handle, int Pid, long Started, string App, string Caption)
{
  [DllImport("user32.dll")] internal static extern nint GetForegroundWindow();
  [DllImport("user32.dll")] private static extern bool IsWindowVisible(nint window);
  [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint window, out int pid);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(nint window, StringBuilder name, int len);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(nint window, StringBuilder text, int len);
  private delegate bool Visitor(nint h, nint arg);
  [DllImport("user32.dll")] private static extern bool EnumChildWindows(nint window, Visitor visitor, nint arg);
  [DllImport("oleacc.dll")]
  private static extern int AccessibleObjectFromWindow(nint window, uint id, ref Guid iid,
      [MarshalAs(UnmanagedType.IDispatch)] out object? result);

  internal static string Class(nint h)
  {
    var b = new StringBuilder(160); GetClassName(h, b, b.Capacity); return b.ToString();
  }
  internal static bool Switching(nint h) =>
    Class(h) is "Shell_TrayWnd" or "Shell_SecondaryTrayWnd" or "MultitaskingViewFrame" or "TaskSwitcherWnd";

  internal static OfficeWindow? Inspect(nint h)
  {
    if (h == 0 || !IsWindowVisible(h)) return null;
    string? kind = Class(h) switch { "XLMAIN" => "EXCEL", "PPTFrameClass" => "POWERPNT", "OpusApp" => "WINWORD", _ => null };
    if (kind == null) return null;
    GetWindowThreadProcessId(h, out int pid);
    using var process = Process.GetProcessById(pid);
    if (!string.Equals(process.ProcessName, kind, StringComparison.OrdinalIgnoreCase)) return null;
    var title = new StringBuilder(1024);
    GetWindowText(h, title, title.Capacity);
    return new(h, pid, process.StartTime.Ticks, kind, title.ToString());
  }
  internal object Bind()
  {
    if (Inspect(Handle) != this) throw new InvalidOperationException("Fenster gewechselt");
    string kind = App switch { "EXCEL" => "EXCEL7", "WINWORD" => "_WwG", _ => "paneClassDC" };
    var found = new List<nint>();
    var alt = new List<nint>();
    EnumChildWindows(Handle, (w, _) =>
    {
      if (!IsWindowVisible(w)) return true;
      GetWindowThreadProcessId(w, out int pid);
      if (pid != Pid) return true;
      string name = Class(w);
      if (name == kind) found.Add(w);
      if (kind == "paneClassDC" && name == "mdiClass") alt.Add(w);
      return true;
    }, 0);
    if (found.Count == 0 && alt.Count == 1) found = alt;
    Guid id = new("00020400-0000-0000-C000-000000000046");
    if (found.Count != 1 || AccessibleObjectFromWindow(found[0], 0xFFFFFFF0, ref id, out var result) != 0 || result == null)
      throw new InvalidOperationException("Keine eindeutige Office-Ansicht");
    return result;
  }

  internal virtual Source? Capture(Source? expected = null)
  {
    if (expected != null && expected.Window != this) return null;
    dynamic view = Bind();
    try
    {
      if (App == "WINWORD")
      {
        dynamic r = view.Selection.Range;
        if ((int)r.End - (int)r.Start is < 3 or > 950 || (int)r.StoryType != 1) return null;
        string[] lines = ((string)r.Text).Split(['\r', '\n', '\v'], StringSplitOptions.RemoveEmptyEntries);
        var words = Selection.Bullets(lines, "Word");
        return words == null ? null : new(this, (string)view.Document.FullName, (int)r.Start + "-" + (int)r.End, words);
      }
      if (App != "EXCEL") return null;
      dynamic cell = view.Selection;
      if ((int)cell.Areas.Count != 1 || (int)cell.Rows.Count > 41 || (int)cell.Columns.Count > 6 && (int)cell.Rows.Count != 1 ||
          (int)cell.Columns.Count > 40 || (int)cell.Count<2 || cell.MergeCells is not false) return null;
      // Rechecking a live preview must not read the contents of a new selection.
      // Bind the address and workbook to the same range used for Value2.
      dynamic sheet = cell.Worksheet;
      string document = (string)sheet.Parent.FullName, name = (string)sheet.Name;
      string address = ((string)cell.Address).Replace("$", "");
      if (expected != null && !expected.At(document, name, address)) return null;
      // EntireRow.Hidden can report false for a mixed multi-row selection.
      // Compare visible coverage before reading any values, including filtered rows.
      try
      {
        const int VisibleCells=12;
        if((int)cell.SpecialCells(VisibleCells).Count!=(int)cell.Count) return null;
      }
      catch(COMException) { return null; }
      object? data = cell.Value2;
      if (data is not object[,] grid) return null;
      bool dates = grid.GetLength(1) > 1 && cell.Columns[1].NumberFormat is string format &&
          Regex.IsMatch(format, @"(?:yy|dd|mmm)", RegexOptions.IgnoreCase);
      var parsed = Selection.Read(grid,address,false,dates);
      if (parsed == null) return null;
      if(!parsed.Prose)
      {
        int rows=grid.GetLength(0),cols=grid.GetLength(1);
        bool? percent=null;
        // Inspect only the numeric body. A text header can have a different
        // format. A null format within a numeric column is ambiguous.
        int firstCol=rows==1 ? cols-parsed.Count+1 : cols-parsed.Series+1;
        for(int j=firstCol;j<=cols;j++)
        {
          int firstRow=rows==1 ? 1 : rows-parsed.Count+1;
          dynamic body=sheet.Range[cell.Cells[firstRow,j],cell.Cells[rows,j]];
          if(body.NumberFormat is not string fmt) return null;
          bool isPercent=Regex.Replace(fmt, @"""[^""]*""|\\.", "").Contains('%');
          if(percent!=null && percent!=isPercent) return null;
          percent=isPercent;
        }
        parsed=parsed with { Percent=percent==true };
      }
      if (expected != null)
      {
        dynamic current = view.Selection;
        if (!ReferenceEquals((object)current.Worksheet, (object)sheet) ||
            !expected.At((string)sheet.Parent.FullName, (string)sheet.Name,
              ((string)current.Address).Replace("$", ""))) return null;
      }
      return new(this, document, name, parsed);
    }
    finally { Marshal.ReleaseComObject(view); }
  }

  internal virtual Destination? Target()
  {
    dynamic view = Bind();
    try
    {
      if (App == "POWERPNT")
      {
        if ((int)view.Presentation.ReadOnly != 0 || (int)view.ViewType is not (1 or 9)) return null;
        dynamic slide = view.View.Slide;
        int count = slide.Shapes.Count;
        bool empty = true;
        for (int i = 1; i <= count; i++)
        {
          dynamic shape = slide.Shapes[i];
          if ((int)shape.Type != 14 || (int)shape.HasTextFrame != -1 || (int)shape.TextFrame.HasText != 0)
          {
            empty = false; break;
          }
        }
        return new(this, (string)view.Presentation.FullName, (int)slide.SlideID, (int)slide.SlideIndex, count, !empty);
      }
      if (App == "WINWORD")
      {
        dynamic doc = view.Document;
        dynamic range = view.Selection.Range;
        if ((bool)doc.ReadOnly || (int)range.StoryType != 1 || (int)range.Start != (int)range.End ||
           (int)range.Tables.Count != 0 || (int)range.Start != (int)doc.Content.End - 1) return null;
        return new(this, (string)doc.FullName, (int)range.Start, 0, (int)doc.Tables.Count, false);
      }
      return null;
    }
    finally { Marshal.ReleaseComObject(view); }
  }
}

internal sealed record Source(OfficeWindow Window, string Document, string Sheet, Selection Data)
{
  internal bool At(string document, string sheet, string range) =>
    Document == document && Sheet == sheet && Data.Range == range;
  internal bool Matches(Source? other) => other != null && Window == other.Window && Document == other.Document &&
      Sheet == other.Sheet && Data.Same(other.Data);
}
internal sealed record Destination(OfficeWindow Window, string Document, int Id, int Index, int Count, bool NewSlide)
{
  internal bool Word => Window.App == "WINWORD";
  internal string LabelFor(Idea? format=null) => Word ? "Word · Dokumentende" :
    NewSlide || format is Idea.Line or Idea.Bar or Idea.Column ? "Neue Folie nach Folie " + Index : "PowerPoint · Folie " + Index;
  internal string Label=>LabelFor();
}
internal sealed record Suggestion(Source From, Destination To, Idea[] Options,
    System.Windows.Media.Imaging.BitmapSource? Image = null, Design? Style = null);
