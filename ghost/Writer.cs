using System.IO;
using System.Runtime.InteropServices;

namespace GhostCursor;

internal static class Writer
{
  internal static void Apply(Suggestion plan, Idea chosen, Func<bool> focused)
    => ApplyData(plan.To,plan.From.Data,chosen,focused,plan.Style ?? Design.Default);

  internal static void ApplyData(Destination dest, Selection data, Idea chosen, Func<bool> focused, Design style)
  {
    if (!Enum.IsDefined(chosen) || !focused()) throw new InvalidOperationException("Ziel geändert");
    dynamic view = dest.Window.Bind();
    try
    {
      void Guard()
      {
        if(!focused() || OfficeWindow.Inspect(dest.Window.Handle)!=dest.Window)
          throw new InvalidOperationException("Fenster gewechselt");
        if(dest.Word)
        {
          if((string)view.Document.FullName!=dest.Document || (bool)view.Document.ReadOnly)
            throw new InvalidOperationException("Dokument geändert");
        }
        else if((string)view.Presentation.FullName!=dest.Document || (int)view.Presentation.ReadOnly!=0 ||
          (int)view.View.Slide.SlideID!=dest.Id || (int)view.Presentation.Slides[dest.Index].SlideID!=dest.Id)
          throw new InvalidOperationException("Folie geändert");
      }
      Guard();
      if (dest != dest.Window.Target()) throw new InvalidOperationException("Ziel geändert");
      if (dest.Word)
      {
        if (chosen != Idea.Table) throw new InvalidOperationException();
        // Never pass a mutable Selection to Tables.Add. A newly selected
        // paragraph between review and dispatch would otherwise be replaced.
        dynamic doc=view.Document;
        dynamic end=doc.Range(dest.Id,dest.Id);
        if((int)end.Start!=dest.Id || (int)end.End!=dest.Id || (int)doc.Content.End!=dest.Id+1 ||
          (int)end.ContentControls.Count!=0 || (int)doc.ProtectionType!=-1)
          throw new InvalidOperationException("Dokumentende geändert");
        dynamic wordTable = doc.Tables.Add(end, data.Count + 1, data.Series + 1);
        Populate((object)wordTable, data, true, style, Guard);
        return;
      }
      dynamic slide = view.View.Slide;
      if ((int)slide.SlideID != dest.Id) throw new InvalidOperationException("Folie geändert");
      // Creating a chart in a live shape can open Excel in front of the
      // user and leave an empty native cache despite correct workbook cells.
      // The preview always names the next slide for this single import.
      if (chosen is Idea.Line or Idea.Bar or Idea.Column)
      {
        InsertChart((object)view, dest, data, chosen, style, focused);
        return;
      }
      if (dest.NewSlide)
      {
        slide = view.Presentation.Slides.Add(dest.Index + 1, 12);
      }
      int slideId=slide.SlideID;
      int existing=dest.NewSlide?0:dest.Count;
      void OnSlide(int shapes)
      {
        Guard();
        if((int)slide.SlideID!=slideId || (int)slide.SlideIndex!=dest.Index+(dest.NewSlide?1:0) ||
           (int)slide.Shapes.Count!=shapes)throw new InvalidOperationException("Folie übernommen");
      }
      float w = view.Presentation.PageSetup.SlideWidth, h = view.Presentation.PageSetup.SlideHeight;
      float left = w * .08f, top = h * .13f, width = w * .84f, height = h * .74f;
      dynamic s;
      OnSlide(existing);
      if (chosen == Idea.Table)
      {
        s = slide.Shapes.AddTable(data.Count + 1, data.Series + 1, left, top, width, height);
        Populate((object)s.Table, data, false, style, ()=>OnSlide(existing+1));
      }
      else if (chosen == Idea.Points)
      {
        s = slide.Shapes.AddTextbox(1, left, top, width, height);
        OnSlide(existing+1);
        dynamic text = s.TextFrame.TextRange;
        if((string)text.Text!="")throw new InvalidOperationException("Textfeld belegt");
        text.InsertAfter(string.Join("\r", data.Labels));
        text=s.TextFrame.TextRange;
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
      // The document window belongs to the user. Do not select our result.
    }
    // Office tables and charts are live as soon as they appear. Creation
    // does not imply continued ownership. Preserve even a partial result.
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
      int inserted=result.SlideID;
      VerifyChart(()=>
      {
        if(!focused() || OfficeWindow.Inspect(dest.Window.Handle)!=dest.Window ||
           (string)view.Presentation.FullName!=dest.Document || (int)slides.Count!=count+1 ||
           (int)slides[dest.Index].SlideID!=dest.Id || (int)slides[dest.Index+1].SlideID!=inserted ||
           (int)result.Shapes.Count!=1 || (string)result.Shapes[1].Name!=marker ||
           (int)view.View.Slide.SlideID==inserted)
          throw new InvalidOperationException("Diagramm übernommen");
        dynamic chart=result.Shapes[1].Chart;
        int expected=kind==Idea.Line?65:kind==Idea.Bar?57:51;
        if((int)chart.ChartType!=expected || (int)chart.SeriesCollection().Count!=data.Series ||
           !(bool)chart.HasTitle || (string)chart.ChartTitle.Text!=data.Title)return false;
        for(int j=0;j<data.Series;j++)
        {
          dynamic series=chart.SeriesCollection(j+1);
          if((int)series.Points().Count!=data.Count || !MatchesValues(series.Values as Array,data,j) ||
             (string)series.Name!=data.Keys[j] || series.XValues is not Array labels ||
             !labels.Cast<object>().Select(x=>x.ToString()).SequenceEqual(data.Labels))return false;
        }
        return true;
      });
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
        if (!focused() || dest != dest.Window.Target()) throw new InvalidOperationException();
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

  private static void Populate(object table, Selection data, bool word, Design style,Action guard)
  {
    dynamic t = table;
    for (int i = 0; i <= data.Count; i++)
      for (int j = 0; j <= data.Series; j++)
      {
        guard();
        string value = i == 0 ? (j == 0 ? data.Category : data.Keys[j - 1]) : j == 0 ? data.Labels[i - 1] : data.Format(data.Values[i - 1, j - 1]);
        dynamic cell = t.Cell(i + 1, j + 1);
        if (word)
        {
          dynamic r = cell.Range;
          if((int)r.Fields.Count!=0 || (int)r.InlineShapes.Count!=0 || (int)r.ContentControls.Count!=0 ||
            (int)r.Comments.Count!=0 || (string)r.Text!="\r\a")
            throw new InvalidOperationException("Tabellenzelle belegt");
          r.InsertBefore(value);
          if((string)cell.Range.Text!=value+"\r\a")throw new InvalidOperationException("Zelle geändert");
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
          if((string)range.Text!="")throw new InvalidOperationException("Tabellenzelle belegt");
          range.InsertAfter(value);
          if((string)cell.Shape.TextFrame.TextRange.Text!=value)throw new InvalidOperationException("Zelle geändert");
          range.Font.Size = 14;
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
    guard();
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

}
