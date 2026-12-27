using System.IO;
using System.Runtime.InteropServices;

namespace GhostCursor;

internal static class Writer
{
  internal static void Apply(Suggestion plan, Idea chosen, Func<bool> focused)
    => ApplyData(plan.To,plan.From.Data,chosen,focused,plan.Style ?? Design.Default);

  internal static void ApplyData(Destination dest, Selection data, Idea chosen, Func<bool> focused, Design style)
  {
    if (!focused()) throw new InvalidOperationException("Ziel geändert");
    dynamic view = dest.Window.Bind();
    object? createdSlide = null, createdShape = null;
    try
    {
      if (dest != dest.Window.Target() || !focused()) throw new InvalidOperationException("Ziel geändert");
      if (dest.Word)
      {
        if (chosen != Idea.Table) throw new InvalidOperationException();
        dynamic wordTable = view.Document.Tables.Add(view.Selection.Range, data.Count + 1, data.Series + 1);
        createdShape = wordTable;
        Populate((object)wordTable, data, true, style);
        return;
      }
      dynamic slide = view.View.Slide;
      if ((int)slide.SlideID != dest.Id) throw new InvalidOperationException("Folie geändert");
      if (dest.NewSlide && chosen is Idea.Line or Idea.Bar or Idea.Column)
      {
        InsertChart((object)view, dest, data, chosen, style, focused);
        return;
      }
      if (dest.NewSlide)
      {
        slide = view.Presentation.Slides.Add(dest.Index + 1, 12);
        createdSlide = slide;
      }
      float w = view.Presentation.PageSetup.SlideWidth, h = view.Presentation.PageSetup.SlideHeight;
      float left = w * .08f, top = h * .13f, width = w * .84f, height = h * .74f;
      dynamic s;
      if (chosen == Idea.Table)
      {
        s = slide.Shapes.AddTable(data.Count + 1, data.Series + 1, left, top, width, height);
        createdShape = s;
        Populate((object)s.Table, data, false, style);
      }
      else if (chosen == Idea.Points)
      {
        s = slide.Shapes.AddTextbox(1, left, top, width, height);
        createdShape = s;
        dynamic text = s.TextFrame.TextRange;
        text.Text = string.Join("\r", data.Labels);
        text.Font.Size = data.Labels.Sum(x => x.Length) > 300 ? 18 : 24;
        text.ParagraphFormat.Bullet.Visible = -1;
        text.ParagraphFormat.SpaceAfter = 9;
        if (style.Look != Look.Native)
        {
          text.Font.Name = "Aptos";
          text.ParagraphFormat.SpaceAfter = 14;
          if (data.Count > 1 && data.Labels[0].Length <= 88)
          {
            dynamic lead = text.Paragraphs(1,1);
            lead.ParagraphFormat.Bullet.Visible = 0;
            lead.Font.Name = style.Font;
            lead.Font.Bold = -1;
            lead.Font.Size = data.Labels.Sum(x => x.Length) > 300 ? 24 : 32;
            lead.Font.Color.RGB = style.Palette[0];
            lead.ParagraphFormat.SpaceAfter = 24;
          }
        }
        s.TextFrame2.AutoSize = 2;
        if (!((string)text.Text).Contains(data.Labels[0])) throw new InvalidOperationException("Text fehlt");
      }
      else
      {
        int type = chosen == Idea.Line ? 65 : chosen == Idea.Bar ? 57 : 51;
        s = slide.Shapes.AddChart2(-1, type, left, top, width, height);
        createdShape = s;
        PopulateChart((object)s.Chart, data, type, style);
      }
      // The document window belongs to the user. Do not select our result.
    }
    catch
    {
      // Roll back only the objects created in this attempt.
      try
      {
        if (createdSlide != null) ((dynamic)createdSlide).Delete();
        else if (createdShape != null) ((dynamic)createdShape).Delete();
      }
      catch { throw new InvalidOperationException("Bitte die letzte Einfügung prüfen."); }
      throw;
    }
    finally { Marshal.ReleaseComObject(view); }
  }

  private static void InsertChart(object window,Destination dest,Selection data,Idea kind,Design style,Func<bool> focused)
  {
    dynamic view=window;
    string marker="GhostCursor-"+Guid.NewGuid().ToString("N");
    byte[] bytes=ParallelDocuments.ChartSlide(data,kind,style,marker);
    string file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),marker+".pptx");
    dynamic slides=view.Presentation.Slides;
    int count=slides.Count;
    // PowerPoint cannot read a file opened with DeleteOnClose. Keep the
    // write lock until import finishes, then remove the one temporary part.
    using var output=new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.Read);
    try
    {
      output.Write(bytes);
      output.Flush();
      if(!focused() || dest.Window.Target()!=dest || (int)slides.Count!=count ||
         (int)slides[dest.Index].SlideID!=dest.Id || !focused())
        throw new InvalidOperationException("Ziel geändert");
      if((int)slides.InsertFromFile(file,dest.Index,1,1)!=1)
        throw new InvalidOperationException("Diagramm fehlt");
      dynamic result=slides[dest.Index+1];
      if((int)result.Shapes.Count!=1 || (string)result.Shapes[1].Name!=marker)
        throw new InvalidOperationException("Einfügung prüfen");
      try
      {
        dynamic chart=result.Shapes[1].Chart;
        int expected=kind==Idea.Line?65:kind==Idea.Bar?57:51;
        if((int)chart.ChartType!=expected || (int)chart.SeriesCollection().Count!=data.Series)
          throw new InvalidOperationException("Diagrammtyp prüfen");
        for(int j=0;j<data.Series;j++)
        {
          dynamic series=chart.SeriesCollection(j+1);
          if(!MatchesValues(series.Values as Array,data,j) || (string)series.Name!=data.Keys[j] ||
             !((Array)series.XValues).Cast<object>().Select(x=>x.ToString()).SequenceEqual(data.Labels))
            throw new InvalidOperationException("Daten prüfen");
        }
      }
      catch
      {
        if((int)result.Shapes.Count==1 && (string)result.Shapes[1].Name==marker &&
           (int)view.View.Slide.SlideID!=(int)result.SlideID)result.Delete();
        throw;
      }
    }
    finally
    {
      output.Dispose();
      File.Delete(file);
    }
  }

  internal static void InsertText(Destination dest, Draft draft, Func<bool> focused, Design? style = null)
  {
    if (!focused() || dest != dest.Window.Target()) throw new InvalidOperationException();
    string text = draft.Body.Replace("\r\n", "\n").Replace('\r', '\n').Trim();
    if (!Drafts.Allowed(text)) throw new InvalidOperationException();
    if (dest.Word)
    {
      dynamic view = dest.Window.Bind();
      try
      {
        if (dest != dest.Window.Target() || !focused()) throw new InvalidOperationException();
        dynamic range = view.Document.Range(dest.Id, dest.Id);
        range.InsertAfter((dest.Id == 0 ? "" : "\r") + text.Replace('\n', '\r'));
      }
      finally { Marshal.ReleaseComObject(view); }
      return;
    }
    if (draft.Kind is not (TaskKind.Slides or TaskKind.Combine)) throw new InvalidOperationException();
    var points = text.Split('\n', StringSplitOptions.RemoveEmptyEntries)
      .Select(s => s.Trim().TrimStart('•', '-', '*', ' ')).Where(s => s.Length > 0).ToArray();
    if (points.Length is < 1 or > 8 || points.Sum(p => p.Length) > 950) throw new InvalidOperationException();
    var data = new Selection(points, [], new double[points.Length, 0], false, false, "Entwurf");
    Apply(new(new(dest.Window, "", "", data), dest, [Idea.Points], Style: style), Idea.Points, focused);
  }

  private static void Populate(object table, Selection data, bool word, Design style)
  {
    dynamic t = table;
    for (int i = 0; i <= data.Count; i++)
      for (int j = 0; j <= data.Series; j++)
      {
        string value = i == 0 ? (j == 0 ? data.Category : data.Keys[j - 1]) : j == 0 ? data.Labels[i - 1] : data.Format(data.Values[i - 1, j - 1]);
        dynamic cell = t.Cell(i + 1, j + 1);
        if (word)
        {
          dynamic r = cell.Range;
          r.Text = value;
          if (style.Look != Look.Native)
          {
            r.ParagraphFormat.Alignment = j > 0 ? 2 : 0;
            r.Font.Name = i == 0 ? style.Font : "Aptos";
            r.Font.Color = i == 0 ? 0xFFFFFF : 0x362719;
            cell.Shading.BackgroundPatternColor = i == 0 ? style.Palette[0] : i % 2 == 0 ? 0xF9F5F2 : 0xFFFFFF;
          }
        }
        else
        {
          dynamic range = cell.Shape.TextFrame.TextRange;
          range.Text = value; range.Font.Size = 14;
          if (style.Look != Look.Native)
          {
            range.ParagraphFormat.Alignment = j > 0 ? 3 : 1;
            range.Font.Name = i == 0 ? style.Font : "Aptos";
            range.Font.Bold = i == 0 ? -1 : 0;
            range.Font.Color.RGB = i == 0 ? 0xFFFFFF : 0x362719;
            cell.Shape.Fill.Solid();
            cell.Shape.Fill.ForeColor.RGB = i == 0 ? style.Palette[0] : i % 2 == 0 ? 0xF9F5F2 : 0xFFFFFF;
          }
        }
      }
    if (word) { t.Rows[1].Range.Bold = -1; t.Borders.Enable = 1; }
    if ((int)t.Rows.Count != data.Count + 1 || (int)t.Columns.Count != data.Series + 1) throw new InvalidOperationException("Tabelle prüfen");
  }

  // COM posts completion messages to this STA. Sleeping here can leave the
  // chart cache stuck at zero points while Excel already contains the values.
  private static void PumpOffice()
  {
    var frame = new System.Windows.Threading.DispatcherFrame();
    var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };
    timer.Tick += (_, _) => { timer.Stop(); frame.Continue = false; };
    timer.Start();
    try { System.Windows.Threading.Dispatcher.PushFrame(frame); }
    finally { timer.Stop(); }
  }

  internal static bool MatchesValues(Array? actual, Selection data, int column)
  {
    if (actual == null || actual.Rank != 1 || actual.Length != data.Count) return false;
    for (int i=0;i<data.Count;i++)
    {
      object? entry=actual.GetValue(i+actual.GetLowerBound(0));
      if (entry is not (double or float or decimal or int or long or short) ||
          Convert.ToDouble(entry)!=data.Values[i,column]) return false;
    }
    return true;
  }

  internal static void VerifyChart(Func<bool> ready,int timeout=15000)
  {
    var clock=System.Diagnostics.Stopwatch.StartNew();
    for (;;)
    {
      try { if (ready()) return; }
      catch (COMException e) when (e.HResult is unchecked((int)0x80010001) or unchecked((int)0x8001010A)) { }
      if (clock.ElapsedMilliseconds>=timeout) throw new InvalidOperationException("Diagrammdaten nicht bestätigt");
      PumpOffice();
    }
  }

  private static object Embedded(object source)
  {
    dynamic data = source;
    var clock = System.Diagnostics.Stopwatch.StartNew();
    bool activated = false;
    for (; ; )
    {
      PumpOffice();
      if (!activated && clock.ElapsedMilliseconds > 1800) { data.Activate(); activated = true; }
      try { if (data.Workbook is object book) return book; }
      catch (COMException) when (clock.ElapsedMilliseconds < 18000) { }
      if (clock.ElapsedMilliseconds >= 18000) throw new TimeoutException("Diagrammdaten noch nicht verfügbar.");
    }
  }

  private static void PopulateChart(object graph, Selection data, int type, Design style)
  {
    dynamic chart = graph;
    dynamic chartData = chart.ChartData;
    if ((bool)chartData.IsLinked) throw new InvalidOperationException("Externes Diagramm");
    dynamic book = Embedded(chartData);
    int n = data.Count, m = data.Series;
    try
    {
      dynamic sheet = book.Worksheets[1];
      string end = ((char)('A' + m)).ToString() + (n + 1);
      sheet.UsedRange.ClearContents();
      dynamic range = sheet.Range["A1:" + end];
      sheet.Range["A1:A" + (n + 1)].NumberFormat = "@";
      sheet.Range["A1:" + ((char)('A' + m)) + "1"].NumberFormat = "@";
      var values = new object[n + 1, m + 1];
      values[0, 0] = Literal(data.Category);
      for (int j = 0; j < m; j++) values[0, j + 1] = Literal(data.Keys[j]);
      for (int i = 0; i < n; i++)
      {
        values[i + 1, 0] = Literal(data.Labels[i]);
        for (int j = 0; j < m; j++) values[i + 1, j + 1] = data.Values[i, j];
      }
      range.Value2 = values;
      if (range.HasFormula is not false) throw new InvalidOperationException("Unerwartete Formel");
      Array written = range.Value2;
      for (int i=0;i<n;i++)
        for (int j=0;j<m;j++)
          if (written.GetValue(i+1+written.GetLowerBound(0),j+1+written.GetLowerBound(1)) is not double number ||
              number != data.Values[i,j]) throw new InvalidOperationException("Tabellenwerte nicht bestätigt");
      if (data.Percent) sheet.Range["B2:" + end].NumberFormat = "0.##%";
      chart.SetSourceData("='" + ((string)sheet.Name).Replace("'", "''") + "'!$A$1:$" + (char)('A' + m) + "$" + (n + 1), 2);
      chart.ChartType = type;
      chart.HasLegend = m > 1;
      if (m > 1) chart.Legend.Position = -4107;
      chart.HasTitle = true;
      chart.ChartTitle.Text = data.Title;
      chart.Refresh();
      var palette = style.Palette;
      if (style.Look != Look.Native)
      {
        chart.ChartTitle.Font.Name = style.Font;
        chart.ChartTitle.Font.Bold = true;
        chart.ChartTitle.Font.Color = palette[0];
      }
    }
    finally { book.Close(true); }
    // PowerPoint may not publish the final series until the workbook closes.
    // Reacquire each series on every read. Never retry a write.
    VerifyChart(() =>
    {
      if ((int)chart.SeriesCollection().Count != m || (int)chart.ChartType != type) return false;
      for (int j=0;j<m;j++)
      {
        dynamic series=chart.SeriesCollection(j+1);
        if ((int)series.Points().Count != n || !MatchesValues(series.Values as Array,data,j)) return false;
      }
      return true;
    });
    // Closing the embedded workbook can replace series and reset formatting.
    // Use the live chart's accent slots only after the workbook has closed.
    for (int j = 0; j < data.Series; j++)
    {
      dynamic series = chart.SeriesCollection(j + 1);
      dynamic foreground = type == 65 ? series.Format.Line.ForeColor : series.Format.Fill.ForeColor;
      if (style.Look == Look.Native) foreground.ObjectThemeColor = 5+j;
      else foreground.RGB = style.Palette[j];
    }
  }
  private static string Literal(string value) => value.Length > 0 && "=+-@'".Contains(value[0]) ? "'" + value : value;
}
