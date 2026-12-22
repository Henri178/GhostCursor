using System.Runtime.InteropServices;

namespace GhostCursor;

internal static class Writer
{
  internal static void Apply(Suggestion plan, Idea chosen, Func<bool> focused)
  {
    var dest = plan.To;
    var data = plan.From.Data;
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
        Populate((object)wordTable, data, true);
        return;
      }
      dynamic slide = view.View.Slide;
      if ((int)slide.SlideID != dest.Id) throw new InvalidOperationException("Folie geändert");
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
        Populate((object)s.Table, data, false);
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
        s.TextFrame2.AutoSize = 2;
        if (!((string)text.Text).Contains(data.Labels[0])) throw new InvalidOperationException("Text fehlt");
      }
      else
      {
        int type = chosen == Idea.Line ? 65 : chosen == Idea.Bar ? 57 : 51;
        s = slide.Shapes.AddChart2(-1, type, left, top, width, height);
        createdShape = s;
        PopulateChart((object)s.Chart, data, type);
      }
      if (createdSlide != null && (int)slide.SlideIndex == dest.Index + 1)
        view.View.GotoSlide(dest.Index + 1);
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

  internal static void InsertText(Destination dest, Draft draft, Func<bool> focused)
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
    Apply(new(new(dest.Window, "", "", data), dest, [Idea.Points]), Idea.Points, focused);
  }

  private static void Populate(object table, Selection data, bool word)
  {
    dynamic t = table;
    for (int i = 0; i <= data.Count; i++)
      for (int j = 0; j <= data.Series; j++)
      {
        string value = i == 0 ? (j == 0 ? "Kategorie" : data.Keys[j - 1]) : j == 0 ? data.Labels[i - 1] : data.Format(data.Values[i - 1, j - 1]);
        dynamic cell = t.Cell(i + 1, j + 1);
        if (word) cell.Range.Text = value;
        else
        {
          dynamic range = cell.Shape.TextFrame.TextRange;
          range.Text = value; range.Font.Size = 14;
        }
      }
    if (word) { t.Rows[1].Range.Bold = -1; t.Borders.Enable = 1; }
    if ((int)t.Rows.Count != data.Count + 1 || (int)t.Columns.Count != data.Series + 1) throw new InvalidOperationException("Tabelle prüfen");
  }

  private static object Embedded(object source)
  {
    dynamic data = source;
    var clock = System.Diagnostics.Stopwatch.StartNew();
    bool activated = false;
    for (; ; )
    {
      var frame = new System.Windows.Threading.DispatcherFrame();
      var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(180) };
      timer.Tick += (_, _) => { timer.Stop(); frame.Continue = false; };
      timer.Start(); System.Windows.Threading.Dispatcher.PushFrame(frame);
      if (!activated && clock.ElapsedMilliseconds > 1800) { data.Activate(); activated = true; }
      try { if (data.Workbook is object book) return book; }
      catch (COMException) when (clock.ElapsedMilliseconds < 18000) { }
      if (clock.ElapsedMilliseconds >= 18000) throw new TimeoutException("Diagrammdaten noch nicht verfügbar.");
    }
  }

  private static void PopulateChart(object graph, Selection data, int type)
  {
    dynamic chart = graph;
    dynamic chartData = chart.ChartData;
    if ((bool)chartData.IsLinked) throw new InvalidOperationException("Externes Diagramm");
    dynamic book = Embedded(chartData);
    try
    {
      dynamic sheet = book.Worksheets[1];
      int n = data.Count, m = data.Series;
      string end = ((char)('A' + m)).ToString() + (n + 1);
      sheet.UsedRange.ClearContents();
      dynamic range = sheet.Range["A1:" + end];
      sheet.Range["A1:A" + (n + 1)].NumberFormat = "@";
      sheet.Range["A1:" + ((char)('A' + m)) + "1"].NumberFormat = "@";
      var values = new object[n + 1, m + 1];
      values[0, 0] = "Kategorie";
      for (int j = 0; j < m; j++) values[0, j + 1] = Literal(data.Keys[j]);
      for (int i = 0; i < n; i++)
      {
        values[i + 1, 0] = Literal(data.Labels[i]);
        for (int j = 0; j < m; j++) values[i + 1, j + 1] = data.Values[i, j];
      }
      range.Value2 = values;
      if (range.HasFormula is not false) throw new InvalidOperationException("Unerwartete Formel");
      if (data.Percent) sheet.Range["B2:" + end].NumberFormat = "0.##%";
      chart.SetSourceData("='" + ((string)sheet.Name).Replace("'", "''") + "'!$A$1:$" + (char)('A' + m) + "$" + (n + 1), 2);
      chart.ChartType = type;
      chart.HasLegend = m > 1;
      if (m > 1) chart.Legend.Position = -4107;
      chart.HasTitle = true;
      chart.ChartTitle.Text = data.Title;
      int[] palette = [0x836312, 0x337FEE, 0x966B59, 0x4F599A, 0x826770];
      if ((int)chart.SeriesCollection().Count != m || (int)chart.ChartType != type)
        throw new InvalidOperationException("Reihen oder Typ falsch");
      for (int j = 0; j < m; j++)
      {
        dynamic series = chart.SeriesCollection(j + 1);
        if (type == 65) series.Format.Line.ForeColor.RGB = palette[j];
        else series.Format.Fill.ForeColor.RGB = palette[j];
        if ((int)series.Points().Count != n) throw new InvalidOperationException("Datenpunkte fehlen");
        Array actual = series.Values;
        for (int i = 0; i < n; i++)
          if (Convert.ToDouble(actual.GetValue(i + actual.GetLowerBound(0))) != data.Values[i, j])
            throw new InvalidOperationException("Diagrammwerte weichen ab");
      }
    }
    finally { book.Close(true); }
  }
  private static string Literal(string value) => value.Length > 0 && "=+-@'".Contains(value[0]) ? "'" + value : value;
}
