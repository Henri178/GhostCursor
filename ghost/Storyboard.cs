using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace GhostCursor;

internal sealed record SlidePage(Tool Source, string Heading, string[] Points)
{
  internal string Text => Heading + "\n" + string.Join("\n", Points.Select(p => "• " + p));
  // Only emphasize a single, explicit positive observation. Keep ranges,
  // estimates, forecasts, dates and comparisons in their full sentence.
  internal string? Metric
  {
    get
    {
      if (Points.Length != 1 || Regex.Matches(Points[0],@"\d+(?:[,.]\d+)?").Count != 1) return null;
      var m = Regex.Match(Points[0],@"\b(?:liegt bei|beträgt|erreicht)\s+(\d{1,3}(?:[,.]\d{1,2})?)\s*(?:%|Prozent)\.?$",RegexOptions.IgnoreCase);
      return m.Success && !Regex.IsMatch(Points[0],@"\b(?:nicht|kein\w*|ziel\w*|prognose\w*|schätzung\w*)\b",RegexOptions.IgnoreCase)
        ? m.Groups[1].Value + " %" : null;
    }
  }
}

internal static class Storyboard
{
  // Use only complete, bounded excerpts. The preview and Office use the same
  // pages, with no second model pass or extra read of any source.
  internal static Draft? Prepare(Sample[] sources, Design design)
  {
    if (sources.Length is < 1 or > 3 || sources.Any(s => s.Paths != null ||
        s.Source.Tool is Tool.Code or Tool.Mail || !Drafts.Allowed(s.Text))) return null;
    var pages = new List<SlidePage>();
    foreach (var source in sources)
    {
      var lines = Drafts.Sentences(source.Text).Where(s => s.Length <= 175).ToArray();
      if (lines.Length < 2) return null;
      int count = sources.Length > 1 ? 1 : Math.Clamp((lines.Length + design.Points) / (design.Points + 1), 2, 5);
      if (lines.Length < count * 2) return null;
      for (int i = 0; i < count; ++i)
      {
        var group = lines[(i * lines.Length / count)..((i + 1) * lines.Length / count)];
        var lead = group[0];
        var points = group.Skip(1).ToArray();
        if (points.Length > design.Points) points = Drafts.MainPoints(points,design.Points);
        pages.Add(new(source.Source.Tool,lead,points));
      }
    }
    var body = string.Join("\n\n", pages.Select((p,i) => $"{i+1:00}   {p.Text}"));
    return Drafts.Allowed(body) ? new(TaskKind.Deck, $"{pages.Count} Folien", body, Pages: pages.ToArray()) : null;
  }

  internal static void Insert(Destination dest, Draft draft, Design style, Func<bool> valid)
  {
    if (dest.Word || draft.Kind != TaskKind.Deck || draft.Pages is not { Length: >=2 and <=5 } pages ||
        !valid() || dest != dest.Window.Target()) throw new InvalidOperationException();
    dynamic view = dest.Window.Bind();
    var added = new List<object>();
    try
    {
      dynamic presentation = view.Presentation;
      dynamic slides = presentation.Slides;
      int original = slides.Count;
      float w = presentation.PageSetup.SlideWidth, h = presentation.PageSetup.SlideHeight;
      if (w/h is < 1.15f or > 2.2f) throw new InvalidOperationException("Folienformat prüfen");
      void Guard()
      {
        if (!valid() || (string)view.Presentation.FullName != dest.Document ||
            (int)slides.Count != original + added.Count || (int)slides[dest.Index].SlideID != dest.Id ||
            (int)presentation.ReadOnly != 0) throw new InvalidOperationException("Ziel geändert");
        int current = view.View.Slide.SlideID;
        if (current != dest.Id && !added.Any(x => (int)((dynamic)x).SlideID == current))
          throw new InvalidOperationException("Folie gewechselt");
      }
      if (dest.Window.Target() != dest) throw new InvalidOperationException();
      foreach (var page in pages)
      {
        Guard();
        dynamic slide = slides.Add(dest.Index + added.Count + 1, 12);
        added.Add((object)slide);
        Guard();
        slide.FollowMasterBackground = 0;
        slide.Background.Fill.Solid();
        slide.Background.Fill.ForeColor.RGB = 0xFFFFFF;
        int accent = style.Look == Look.Native
          ? (int)slide.Design.SlideMaster.Theme.ThemeColorScheme.Colors(5).RGB : style.Palette[0];
        dynamic rule = slide.Shapes.AddShape(1, w*.075f,h*.104f,w*.055f,h*.009f);
        rule.Line.Visible = 0;
        rule.Fill.Solid();
        rule.Fill.ForeColor.RGB = accent;
        void Box(string value, float x, float y, float width, float height, float size, int color, bool bold)
        {
          dynamic shape = slide.Shapes.AddTextbox(1,w*x,h*y,w*width,h*height);
          dynamic frame = shape.TextFrame;
          frame.AutoSize = 0;
          frame.WordWrap = -1;
          frame.MarginLeft = frame.MarginTop = frame.MarginRight = frame.MarginBottom = 0f;
          dynamic range = frame.TextRange;
          range.Text = value;
          range.Font.Name = bold ? style.Font : "Aptos";
          range.Font.Color.RGB = color;
          range.Font.Size = h*size;
          range.Font.Bold = bold ? -1 : 0;
          range.ParagraphFormat.Bullet.Visible = 0;
          range.ParagraphFormat.Alignment = 1;
          shape.TextFrame2.AutoSize = 2;
          if ((string)range.Text != value) throw new InvalidOperationException("Text prüfen");
        }
        Box($"{added.Count:00}   /   {pages.Length:00}",.15f,.088f,.32f,.048f,.031f,0x645344,true);
        Box(page.Heading,.075f,.18f,.85f,.265f,.075f,0x302117,true);
        if (page.Metric is string number)
        {
          // Use the theme only for decoration. A pale brand color must not
          // reduce contrast for the number or the source statement.
          Box(number,.068f,.43f,.43f,.29f,.19f,0x302117,true);
          Box(page.Points[0],.52f,.49f,.40f,.32f,.054f,0x453526,false);
          dynamic underline=slide.Shapes.AddShape(1,w*.075f,h*.81f,w*.85f,h*.006f);
          underline.Line.Visible=0;
          underline.Fill.Solid();
          underline.Fill.ForeColor.RGB=accent;
          continue;
        }
        float step = .47f / page.Points.Length;
        for (int i=0;i<page.Points.Length;i++)
        {
          float top = .46f + i*step;
          Box($"{i+1:00}",.075f,top,.06f,step*.94f,.035f,0x695748,true);
          Box(page.Points[i],.15f,top,.77f,step*.94f,page.Points.Length == 1 ? .065f : .046f,0x453526,false);
        }
      }
      Guard();
      view.View.GotoSlide(dest.Index+1);
    }
    catch
    {
      foreach (dynamic slide in added.AsEnumerable().Reverse())
        try { slide.Delete(); } catch { /* The caller reports an unconfirmed action. */ }
      throw;
    }
    finally { Marshal.ReleaseComObject(view); }
  }
}
