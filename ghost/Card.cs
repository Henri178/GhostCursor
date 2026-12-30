using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
using static GhostCursor.Preview;

namespace GhostCursor;

internal sealed partial class Card : Window
{
  private readonly StackPanel root = new();
  private readonly Border frame;
  private readonly Grid canvas = new();
  internal StackPanel Body => root;
  private readonly Brush secondary = Ink("#606477"), ice = Ink("#1953E6");
  private static readonly Brush TextInk=Ink("#0A0B13");
  private static readonly Brush Primary=new LinearGradientBrush(Ink("#4787FF").Color,Ink("#1452F2").Color,74);
  static Card()=>Primary.Freeze();
  private readonly Action pause, skip;
  private readonly Action<Suggestion, Idea> accept;
  private bool anchored = true;
  internal bool Unified { get; set; }
  internal Card(Action pause, Action skip, Action<Suggestion, Idea> accept,
    Func<int,string?,string?>? profilePath=null)
  {
    this.profilePath=profilePath ?? Preferences.Scoped;
    this.pause = pause; this.skip = skip; this.accept = accept;
    WindowStyle = WindowStyle.None;
    AllowsTransparency = true; Background = Brushes.Transparent;
    SizeToContent = SizeToContent.Height;
    Topmost = true; ShowActivated = false; ShowInTaskbar = true;
    ResizeMode = ResizeMode.NoResize;
    Title = "GhostCursor"; FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");
    Width = 402; UseLayoutRounding = true;
    TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
    frame = new Border
    {
      Child = root,
      Background = new LinearGradientBrush(Color.FromRgb(249,249,252), Color.FromRgb(234,238,249), 34),
      CornerRadius = new(20),
      Padding = new(16, 12, 16, 16),
      BorderBrush = Brushes.White,
      Margin = new(9),
      BorderThickness = new(1)
    };
    canvas.Children.Add(new Border
    {
      CornerRadius=frame.CornerRadius, Margin=frame.Margin, Background=Brushes.White,
      Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius=13,ShadowDepth=3,Direction=270,Color=Ink("#5A699C").Color,Opacity=0.24 }
    });
    canvas.Children.Add(frame);
    Content = canvas;
    SizeChanged += (_, _) => Place();
    KeyDown += (_, e) => { if (e.Key == Key.Escape) { if (inSettings && page!=0) Page(ParentPage()); else skip(); } };
    Welcome();
  }
  private void Place()
  {
    var area = SystemParameters.WorkArea;
    if (anchored) { Left = area.Right - ActualWidth - 22; Top = area.Bottom - ActualHeight - 20; }
    else { Top = Math.Clamp(Top, area.Top, Math.Max(area.Top, area.Bottom - ActualHeight)); Left = Math.Clamp(Left, area.Left, Math.Max(area.Left, area.Right - ActualWidth)); }
  }
  private TextBlock Label(string text, double size = 13, Brush? color = null, bool bold = false) => new()
  {
    Text = text,
    Foreground = color ?? TextInk,
    FontSize = size,
    FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
    TextWrapping = TextWrapping.Wrap,
    VerticalAlignment = VerticalAlignment.Center
  };
  private Button Btn(string caption, Action handler, bool primary = false, string? hint = null)
  {
    var b = new Button
    {
      Content = caption,
      HorizontalContentAlignment=HorizontalAlignment.Center,
      Foreground = primary ? Brushes.White : Ink("#343748"),
      Background = primary ? Primary : Ink("#E2E6F2"),
      BorderThickness = new(0),
      FontSize = 13,
      FontWeight = FontWeights.SemiBold,
      Cursor = Cursors.Hand,
      Padding = new(11, 7, 11, 7),
      MinHeight = 32,
      ToolTip = hint ?? caption
    };
    var border = new FrameworkElementFactory(typeof(Border));
    border.SetValue(Border.CornerRadiusProperty, new CornerRadius(12));
    border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(BackgroundProperty));
    border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(PaddingProperty));
    var content = new FrameworkElementFactory(typeof(ContentPresenter));
    content.SetValue(HorizontalAlignmentProperty, new TemplateBindingExtension(HorizontalContentAlignmentProperty));
    content.SetValue(VerticalAlignmentProperty, VerticalAlignment.Center);
    border.AppendChild(content);
    b.Template = new ControlTemplate(typeof(Button)) { VisualTree = border };
    var fill = b.Background;
    b.MouseEnter += (_, _) => b.Background = primary ? Ink("#164FE1") : Ink("#D7DFF1");
    b.MouseLeave += (_, _) => b.Background = fill;
    AutomationProperties.SetName(b, hint ?? caption);
    b.GotKeyboardFocus += (_, _) => b.Background = primary ? Ink("#1049C5") : Ink("#CCD9F6");
    b.LostKeyboardFocus += (_, _) => b.Background = fill;
    b.Click += (_, _) => handler();
    return b;
  }
  private void Header(bool running, bool mini = false, bool parallel = false, bool studio = false)
  {
    profileView=null;
    updateParallel=null;
    parallelMessage=null;
    parallelBadge=null;
    slideReview=null;
    parkedRows=null;
    reviewOptions=null;
    writeProgress=null;
    inSettings=false;
    Width = mini && pinned==null && !parallel ? 354 : 448;
    frame.Padding = new Thickness(16, mini ? 9 : 18, 16, mini ? 10 : 19);
    root.Children.Clear();
    var row = new DockPanel { Margin=new(5,0,1,0) };
    var quit = Btn("×", () => { if (Unified && Navigate!=null) Navigate("quit"); else Close(); }, false, "GhostCursor beenden");
    quit.Content=Glyph("close",14);
    quit.MinHeight=26;quit.Height=26;quit.Width=26;quit.Padding=new(0);
    DockPanel.SetDock(quit, Dock.Right); row.Children.Add(quit);
    if (running)
    {
      var stop = Btn("Pause", pause, false, "Beobachtung pausieren");
      stop.Margin = new(0, 0, 6, 0);
      DockPanel.SetDock(stop, Dock.Right); row.Children.Add(stop);
    }
    if(running && !studio) AddParallel(row,parallel);
    if (Unified && mini && running && pinned==null && !parallel)
    {
      var ask = Btn("Fragen", () => Navigate?.Invoke("assistant"), false, "Assistent öffnen");
      ask.Margin = new(0,0,6,0);
      DockPanel.SetDock(ask,Dock.Right); row.Children.Add(ask);
    }
    var mark=Glyph("brand",24);
    mark.Margin=new(0,0,11,0);
    if (Unified)
    {
      mark.Cursor=Cursors.Hand;mark.ToolTip="Assistent öffnen";
      mark.MouseLeftButtonUp+=(_,_)=>Navigate?.Invoke("assistant");
    }
    row.Children.Add(mark);
    var title = Label("GhostCursor", 16, null, true);
    title.Cursor = Cursors.SizeAll;
    title.MouseLeftButtonDown += (_, e) => { if (e.LeftButton == MouseButtonState.Pressed) { anchored = false; DragMove(); } };
    row.Children.Add(title);
    root.Children.Add(row);
  }
  internal void Welcome(bool paused = false)
  {
    Header(false);
    inSettings=true;
    Settings(paused);
  }
  internal void Idle(string hint, bool running = true,bool parallel=false)
  {
    Header(running, true,parallel);
    var line = Label(hint, 12, secondary); line.Margin = new(1, 4, 0, 3); root.Children.Add(line);
  }
  internal void Offer(Suggestion proposal, Idea? choice = null)
  {
    var data = proposal.From.Data;
    var chosen = choice ?? proposal.Options[0];
    Header(true,parallel:!data.Prose);
    var source = Label((data.Prose ? data.Range + "  ·  " + data.Count + " Punkte" : "Excel  ·  " + data.Range + "  ·  " + data.Count + " × " + data.Series + " Werte"), 12, ice, true);
    source.Margin = new(1, 15, 0, 4); root.Children.Add(source);
    var heading = Label(data.Title, 21, null, true);
    heading.MaxHeight = 56; heading.Margin = new(0, 1, 0, 11); root.Children.Add(heading);
    FrameworkElement graph = chosen == proposal.Options[0] && proposal.Image is { } prepared
        ? new Image { Source = prepared, Height = 151, Stretch = Stretch.Fill }
        : new Preview(data, chosen, proposal.Style) { Height = 151, ClipToBounds = true };
    AutomationProperties.SetName(graph, "Vorschau " + NameFor(chosen) + " · " + data.Title);
    root.Children.Add(new Border { Background = Ink("#FAFBFF"), CornerRadius = new(12), Padding = new(9, 12, 9, 8), Child = graph });
    if (proposal.Options.Length > 1)
    {
      var choices = new UniformGrid { Rows = 1, Margin = new(0, 3, 0, 3) };
      foreach (var kind in proposal.Options.OrderBy(i => i))
      {
        var button = Segment(NameFor(kind), () => Offer(proposal, kind), chosen == kind);
        button.Padding = new(1, 6, 1, 6); button.Margin = new(0, 0, 4, 0); choices.Children.Add(button);
      }
      root.Children.Add(Well(choices,new(0,10,0,0)));
    }
    string detail = chosen is Idea.Table or Idea.Points && data.Count > 5 ? $" · Vorschau 5 von {data.Count}" : "";
    string look = proposal.Style is { Look: not Look.Native } s ? " · " + s.Name :
      chosen is Idea.Line or Idea.Bar or Idea.Column ? " · Farben der Präsentation" : "";
    var target = Label(proposal.To.LabelFor(chosen) + detail + look, 13, secondary);
    target.Margin = new(1, 14, 0, 12); root.Children.Add(target);
    var actions = new DockPanel();
    var discard = Btn("Verwerfen", skip); discard.Margin = new(0, 0, 8, 0);
    actions.Children.Add(discard);
    actions.Children.Add(Btn("Übernehmen  →", () => accept(proposal, chosen), true));
    root.Children.Add(actions);
  }
  private static string NameFor(Idea choice) => choice switch
  {
    Idea.Column => "Säulen",
    Idea.Line => "Linie",
    Idea.Bar => "Balken",
    Idea.Points => "Liste",
    _ => "Tabelle"
  };
  internal void Export(string path)
  {
    canvas.Measure(new Size(Width, double.PositiveInfinity));
    canvas.Arrange(new Rect(0, 0, Width, canvas.DesiredSize.Height));
    canvas.UpdateLayout();
    var p = new RenderTargetBitmap((int)Width * 2, (int)Math.Ceiling(canvas.ActualHeight * 2), 192, 192, PixelFormats.Pbgra32);
    p.Render(canvas);
    var file = new PngBitmapEncoder(); file.Frames.Add(BitmapFrame.Create(p));
    using var output = File.Create(path); file.Save(output);
  }
}
