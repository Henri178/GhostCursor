using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace GhostCursor;

internal sealed record SlidePage(Tool Source, string Heading, string[] Points)
{
  internal ValuePlot? Plot { get; init; }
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
  private sealed record ShapeState(int Id,float X,float Y,float Width,float Height,float Angle,
    int Color,string? Text,string? Face,float Size,int Bold,int Italic,
    string Name,string Alt,string Title,int Visible,int Line,int Fill,float Transparency);
  private static bool ContentMatches(object item,string? expected)
  {
    dynamic shape=item;
    return expected==null ? (int)shape.HasTextFrame==0 || (int)shape.TextFrame.HasText==0
      : (string)shape.TextFrame.TextRange.Text==expected;
  }
  private static ShapeState Snapshot(object item,string? expected)
  {
    dynamic shape=item;
    dynamic? text=expected==null?null:shape.TextFrame.TextRange;
    if(!ContentMatches(item,expected))throw new InvalidOperationException();
    return new((int)shape.Id,(float)shape.Left,(float)shape.Top,(float)shape.Width,(float)shape.Height,
      (float)shape.Rotation,text==null?(int)shape.Fill.ForeColor.RGB:(int)text.Font.Color.RGB,
      expected,text==null?null:(string)text.Font.Name,text==null?0:(float)text.Font.Size,
      text==null?0:(int)text.Font.Bold,text==null?0:(int)text.Font.Italic,
      (string)shape.Name,(string)shape.AlternativeText,(string)shape.Title,(int)shape.Visible,
      (int)shape.Line.Visible,(int)shape.Fill.Visible,(float)shape.Fill.Transparency);
  }

  // Office returns COLORREF with red in the low byte.
  internal static int Ink(int background,int preferred)
  {
    static double Channel(int value)
    {
      double c=(value&255)/255d;
      return c<=.04045?c/12.92:Math.Pow((c+.055)/1.055,2.4);
    }
    static double Light(int color)=>.05+.2126*Channel(color)+.7152*Channel(color>>8)+.0722*Channel(color>>16);
    double a=Light(background),b=Light(preferred);
    if(Math.Max(a,b)/Math.Min(a,b)>=4.5)return preferred;
    return 1.05/a>a/.05?0xFFFFFF:0;
  }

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
    => Write(dest,draft,style,valid,null);

  internal static void InsertAnchored(SlideReview review,Func<bool> valid)
    => Write(review.Anchor.After,review.Draft,review.Style,valid,review.Anchor);

  private static void Write(Destination dest,Draft draft,Design style,Func<bool> valid,SlideAnchor? anchor)
  {
    bool Matches()=>anchor==null ? dest==dest.Window.Target() : anchor.Current();
    if (dest.Word || draft.Kind != TaskKind.Deck || draft.Pages is not { Length: >=1 and <=7 } pages ||
        anchor==null && pages.Length is <2 or >5 || !valid() || !Matches()) throw new InvalidOperationException();
    dynamic view = dest.Window.Bind();
    var added = new List<object>();
    var owned=new Dictionary<int,List<ShapeState>>();
    var backgrounds=new Dictionary<int,int>();
    bool Untouched(object item,bool detailed=false)
    {
      dynamic slide=item;
      int id=slide.SlideID;
      if((int)view.View.Slide.SlideID==id || !owned.TryGetValue(id,out var shapes) ||
         (int)slide.Shapes.Count!=shapes.Count)return false;
      if(detailed && backgrounds.TryGetValue(id,out var background) &&
        ((int)slide.Background.Fill.Type!=1 || (int)slide.Background.Fill.ForeColor.RGB!=background ||
         (int)slide.DisplayMasterShapes!=0 || (int)slide.FollowMasterBackground!=0))return false;
      for(int i=0;i<shapes.Count;i++)
      {
        dynamic shape=slide.Shapes[i+1];
        var expected=shapes[i];
        if((int)shape.Id!=expected.Id || (detailed ? Snapshot((object)shape,expected.Text)!=expected :
          !ContentMatches((object)shape,expected.Text)))return false;
      }
      return true;
    }
    // Text in a rectangle, accessibility metadata and presenter notes
    // can all change without changing the slide's shape count. Only
    // attempt rollback at the original position, on a still-empty notes
    // page. Failure to inspect any Office object preserves the slide.
    bool Removable(object item,int index)
    {
      dynamic slide=item;
      if((int)slide.SlideIndex!=index || (string)view.Presentation.FullName!=dest.Document ||
         (int)slide.Comments.Count!=0 || (int)slide.TimeLine.MainSequence.Count!=0 ||
         (int)slide.Tags.Count!=0)return false;
      dynamic notes=slide.NotesPage.Shapes;
      for(int i=1;i<=(int)notes.Count;i++)
      {
        dynamic part=notes[i];
        if((int)part.Type!=14)return false;
        // A newly created notes page can already contain an automatic
        // slide number. Never exempt the notes body or an edited field.
        if(!ContentMatches((object)part,null) && ((int)part.PlaceholderFormat.Type!=13 ||
            (string)part.TextFrame.TextRange.Text!=((int)slide.SlideNumber).ToString()))return false;
      }
      return Untouched(item,true) && (int)view.View.Slide.SlideID!=(int)slide.SlideID;
    }
    try
    {
      dynamic presentation = view.Presentation;
      dynamic slides = presentation.Slides;
      int original = slides.Count;
      float w = presentation.PageSetup.SlideWidth, h = presentation.PageSetup.SlideHeight;
      if (w/h is < 1.15f or > 2.2f) throw new InvalidOperationException("Folienformat prüfen");
      dynamic master=slides[dest.Index].Design.SlideMaster;
      string titleFont=style.Font,bodyFont="Aptos";
      float inset=.075f;
      int paper=0xFFFFFF;
      int TextColor(int color)=>Ink(paper,color);
      if(style.Look==Look.Native)
      {
        dynamic fill=master.Background.Fill;
        if((int)fill.Type==1 && (float)fill.Transparency==0)paper=(int)fill.ForeColor.RGB;
        dynamic fonts=master.Theme.ThemeFontScheme;
        string major=fonts.MajorFont(1).Name,minor=fonts.MinorFont(1).Name;
        if(!string.IsNullOrWhiteSpace(major))titleFont=major;
        if(!string.IsNullOrWhiteSpace(minor))bodyFont=minor;
        if((int)master.Shapes.HasTitle==-1)
          inset=Math.Clamp((float)master.Shapes.Title.Left/w,.05f,.1f);
      }
      void Guard(bool detailed=false)
      {
        if (!valid() || (string)view.Presentation.FullName != dest.Document ||
            (int)slides.Count != original + added.Count || (int)slides[dest.Index].SlideID != dest.Id ||
            (int)presentation.ReadOnly != 0) throw new InvalidOperationException("Ziel geändert");
        // Validate the active slide until the first write. Thereafter the
        // approved anchor and inserted slide IDs determine the destination.
        if(anchor!=null && ((int)presentation.Windows.Count!=1 || (int)view.Application.SlideShowWindows.Count!=0 ||
           original!=anchor.Length || anchor.NextId!=0 &&
           (int)slides[dest.Index+added.Count+1].SlideID!=anchor.NextId))
          throw new InvalidOperationException("Einfügestelle verschoben");
        if(anchor==null && added.Count==0 && (int)view.View.Slide.SlideID!=dest.Id)
          throw new InvalidOperationException("Folie gewechselt");
        for(int i=0;i<added.Count;i++)
          if((int)slides[dest.Index+i+1].SlideID!=(int)((dynamic)added[i]).SlideID || !Untouched(added[i],detailed))
            throw new InvalidOperationException("Folie geändert oder übernommen");
        if(!valid())throw new InvalidOperationException("Freigabe abgelaufen");
      }
      if (!Matches()) throw new InvalidOperationException();
      foreach (var page in pages)
      {
        Guard();
        dynamic slide = slides.Add(dest.Index + added.Count + 1, 12);
        added.Add((object)slide);
        var created=new List<ShapeState>();
        owned.Add((int)slide.SlideID,created);
        Guard();
        slide.DisplayMasterShapes=0;
        slide.FollowMasterBackground = 0;
        slide.Background.Fill.Solid();
        slide.Background.Fill.ForeColor.RGB = paper;
        backgrounds.Add((int)slide.SlideID,paper);
        int accent = style.Look == Look.Native
          ? (int)master.Theme.ThemeColorScheme.Colors(5).RGB : style.Palette[0];
        void Ready()
        {
          if(!valid() || (int)view.View.Slide.SlideID==(int)slide.SlideID ||
            (int)slide.SlideIndex!=dest.Index+added.Count || (int)slide.Shapes.Count!=created.Count)
            throw new InvalidOperationException("Folie übernommen");
        }
        void Rectangle(PlotPart part)
        {
          Ready();
          dynamic shape=slide.Shapes.AddShape(1,w*part.X,h*part.Y,w*part.Width,h*part.Height);
          shape.Name="GC "+part.Name;
          shape.Line.Visible=0;
          shape.Shadow.Visible=0;
          shape.Fill.Solid();
          shape.Fill.ForeColor.RGB=part.Color;
          created.Add(Snapshot((object)shape,null));
        }
        void Box(string value,float x,float y,float width,float height,float size,int color,bool bold,PlotPart? part=null)
        {
          Ready();
          dynamic shape = slide.Shapes.AddTextbox(1,w*x,h*y,w*width,h*height);
          dynamic frame = shape.TextFrame;
          frame.AutoSize = 0;
          frame.WordWrap = part is { Wrap:false } ? 0 : -1;
          if(part!=null)
          {
            shape.Name="GC "+part.Name;
            frame.VerticalAnchor=3;
          }
          frame.MarginLeft = frame.MarginTop = frame.MarginRight = frame.MarginBottom = 0f;
          dynamic range = frame.TextRange;
          if(!valid() || (int)view.View.Slide.SlideID==(int)slide.SlideID || (string)range.Text!="")
            throw new InvalidOperationException("Textfeld belegt");
          range.InsertAfter(value);
          range=frame.TextRange;
          range.Font.Name = bold ? titleFont : bodyFont;
          range.Font.Color.RGB = TextColor(color);
          range.Font.Size = h*size;
          range.Font.Bold = bold ? -1 : 0;
          range.ParagraphFormat.Bullet.Visible = 0;
          range.ParagraphFormat.Alignment = part?.Right==true ? 3 : 1;
          // Measure the actual PowerPoint glyphs, including fallback fonts.
          float minimum=Math.Min(h*size,14f);
          while((float)range.BoundHeight>height*h+1 || (float)range.BoundWidth>width*w+1)
          {
            float before=range.Font.Size;
            if(before<=minimum)throw new InvalidOperationException("Text zu lang");
            range.Font.Size=Math.Max(minimum,before-1);
            if((float)range.Font.Size>=before)throw new InvalidOperationException();
          }
          created.Add(Snapshot((object)shape,value));
        }
        if(page.Plot!=null)
        {
          int secondary=style.Look==Look.Native ? (int)master.Theme.ThemeColorScheme.Colors(6).RGB : style.Palette[1];
          foreach(var part in PlotLayout.Draw(page,added.Count,pages.Length,inset,paper,accent,secondary))
            if(part.Text is {} value)Box(value,part.X,part.Y,part.Width,part.Height,part.Size,part.Color,part.Bold,part);
            else Rectangle(part);
          continue;
        }
        Rectangle(new("Akzent",inset,.104f,.055f,.009f,PlotLayout.Accent(paper,accent)));
        Box($"{added.Count:00}   /   {pages.Length:00}",inset+.075f,.088f,.32f,.048f,.031f,0x645344,true);
        Box(page.Heading,inset,.18f,1-2*inset,.24f,.075f,0x302117,true);
        if (page.Metric is string number)
        {
          // Use the theme only for decoration. A pale brand color must not
          // reduce contrast for the number or the source statement.
          Box(number,inset-.007f,.43f,.43f,.29f,.19f,0x302117,true);
          Box(page.Points[0],.52f,.49f,.40f,.32f,.054f,0x453526,false);
          Rectangle(new("Linie",inset,.81f,1-2*inset,.006f,PlotLayout.Accent(paper,accent)));
          continue;
        }
        float step = .47f / page.Points.Length;
        for (int i=0;i<page.Points.Length;i++)
        {
          float top = .46f + i*step;
          Box($"{i+1:00}",inset,top,.06f,step*.94f,.035f,0x695748,true);
          Box(page.Points[i],inset+.075f,top,1-2*inset-.075f,step*.94f,page.Points.Length == 1 ? .065f : .046f,0x453526,false);
        }
      }
      Guard(true);
    }
    catch
    {
      for(int i=added.Count-1;i>=0;i--)
        try { if(Removable(added[i],dest.Index+i+1))((dynamic)added[i]).Delete(); } catch { /* Keep on uncertain read. */ }
      throw;
    }
    finally { Marshal.ReleaseComObject(view); }
  }
}
