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

internal sealed class Card : Window
{
  private readonly StackPanel root = new();
  private readonly Border frame;
  private readonly Brush secondary = Ink("#C1D2F0"), ice = Ink("#66D7FF");
  private readonly Action pause, skip;
  private readonly Action<Suggestion, Idea> accept;
  private bool anchored = true;
  internal Card(Action pause, Action skip, Action<Suggestion, Idea> accept)
  {
    this.pause = pause; this.skip = skip; this.accept = accept;
    WindowStyle = WindowStyle.None;
    AllowsTransparency = true; Background = Brushes.Transparent;
    SizeToContent = SizeToContent.Height;
    Topmost = true; ShowActivated = false; ShowInTaskbar = true;
    ResizeMode = ResizeMode.NoResize;
    Title = "GhostCursor"; FontFamily = new FontFamily("Segoe UI");
    Width = 388; UseLayoutRounding = true;
    TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
    frame = new Border
    {
      Child = root,
      Background = new LinearGradientBrush(Color.FromRgb(32, 52, 91), Color.FromRgb(15, 26, 54), 90),
      CornerRadius = new(19),
      Padding = new(16, 12, 16, 16),
      BorderBrush = Ink("#42567F"),
      BorderThickness = new(1)
    };
    Content = frame;
    SizeChanged += (_, _) => Place();
    KeyDown += (_, e) => { if (e.Key == Key.Escape) skip(); };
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
    Foreground = color ?? Brushes.White,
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
      Foreground = primary ? Ink("#0A2350") : Brushes.White,
      Background = primary ? Brushes.White : Ink("#30456E"),
      BorderThickness = new(0),
      FontSize = 13,
      FontWeight = FontWeights.SemiBold,
      Cursor = Cursors.Hand,
      Padding = new(11, 7, 11, 7),
      MinHeight = 32,
      ToolTip = hint ?? caption
    };
    var border = new FrameworkElementFactory(typeof(Border));
    border.SetValue(Border.CornerRadiusProperty, new CornerRadius(10));
    border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(BackgroundProperty));
    border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(PaddingProperty));
    var content = new FrameworkElementFactory(typeof(ContentPresenter));
    content.SetValue(HorizontalAlignmentProperty, HorizontalAlignment.Center);
    content.SetValue(VerticalAlignmentProperty, VerticalAlignment.Center);
    border.AppendChild(content);
    b.Template = new ControlTemplate(typeof(Button)) { VisualTree = border };
    var fill = b.Background;
    b.MouseEnter += (_, _) => b.Background = primary ? ice : Ink("#415D90");
    b.MouseLeave += (_, _) => b.Background = fill;
    AutomationProperties.SetName(b, hint ?? caption);
    b.Click += (_, _) => handler();
    return b;
  }
  private void Header(bool running, bool mini = false)
  {
    Width = mini ? 300 : 388;
    frame.Padding = new Thickness(16, mini ? 8 : 12, 12, mini ? 8 : 16);
    root.Children.Clear();
    var row = new DockPanel();
    var quit = Btn("×", Close, false, "GhostCursor beenden");
    DockPanel.SetDock(quit, Dock.Right); row.Children.Add(quit);
    if (running)
    {
      var stop = Btn("Pause", pause, false, "Beobachtung pausieren");
      stop.Margin = new(0, 0, 6, 0);
      DockPanel.SetDock(stop, Dock.Right); row.Children.Add(stop);
    }
    var mark = Label("◈", 23, ice, true); mark.Margin = new(0, 0, 8, 2); row.Children.Add(mark);
    var title = Label("GhostCursor", 15, null, true);
    title.Cursor = Cursors.SizeAll;
    title.MouseLeftButtonDown += (_, e) => { if (e.LeftButton == MouseButtonState.Pressed) { anchored = false; DragMove(); } };
    row.Children.Add(title);
    root.Children.Add(row);
  }
  internal void Welcome(bool paused = false)
  {
    Header(false);
    var title = Label(paused ? "Vorschläge pausiert" : "Von der Auswahl zur Folie", 21, null, true);
    title.Margin = new(0, 16, 0, 8); root.Children.Add(title);
    var msg = Label("Markiere Zahlen in Excel oder Absätze in Word und wechsle zu PowerPoint. Du siehst einen Entwurf, bevor etwas eingefügt wird.", 14, secondary);
    msg.LineHeight = 21; root.Children.Add(msg);
    var privacy = Label("Nur lokal  ·  Keine Bildschirmaufnahme  ·  Keine Cloud", 12, ice);
    privacy.Margin = new(0, 16, 0, 12); root.Children.Add(privacy);
    root.Children.Add(Btn(paused ? "Fortsetzen" : "Vorschläge aktivieren", pause, true));
  }
  internal void Idle(string hint)
  {
    Header(true, true);
    var line = Label(hint, 12, secondary); line.Margin = new(1, 4, 0, 3); root.Children.Add(line);
  }
  internal void Offer(Suggestion proposal, Idea? choice = null)
  {
    var data = proposal.From.Data;
    var chosen = choice ?? proposal.Options[0];
    Header(true);
    var source = Label((data.Prose ? data.Range + "  ·  " + data.Count + " Punkte" : "Excel  ·  " + data.Range + "  ·  " + data.Count + " × " + data.Series + " Werte"), 12, ice, true);
    source.Margin = new(1, 15, 0, 4); root.Children.Add(source);
    var heading = Label(data.Title, 21, null, true);
    heading.MaxHeight = 56; heading.Margin = new(0, 1, 0, 11); root.Children.Add(heading);
    FrameworkElement graph = chosen == proposal.Options[0] && proposal.Image is { } prepared
        ? new Image { Source = prepared, Height = 151, Stretch = Stretch.Fill }
        : new Preview(data, chosen) { Height = 151, ClipToBounds = true };
    AutomationProperties.SetName(graph, "Vorschau " + NameFor(chosen) + " · " + data.Title);
    root.Children.Add(new Border { Background = Ink("#101F41"), CornerRadius = new(12), Padding = new(9, 12, 9, 8), Child = graph });
    if (proposal.Options.Length > 1)
    {
      var choices = new UniformGrid { Rows = 1, Margin = new(0, 9, -4, 0) };
      foreach (var kind in proposal.Options.OrderBy(i => i))
      {
        var button = Btn(NameFor(kind), () => Offer(proposal, kind), chosen == kind);
        button.Padding = new(1, 6, 1, 6); button.Margin = new(0, 0, 4, 0); choices.Children.Add(button);
      }
      root.Children.Add(choices);
    }
    string detail = chosen is Idea.Table or Idea.Points && data.Count > 5 ? $" · Vorschau 5 von {data.Count}" : "";
    var target = Label(proposal.To.Label + detail, 13, secondary);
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
    frame.Measure(new Size(Width, double.PositiveInfinity));
    frame.Arrange(new Rect(0, 0, Width, frame.DesiredSize.Height));
    frame.UpdateLayout();
    var p = new RenderTargetBitmap((int)Width * 2, (int)Math.Ceiling(frame.ActualHeight * 2), 192, 192, PixelFormats.Pbgra32);
    p.Render(frame);
    var file = new PngBitmapEncoder(); file.Frames.Add(BitmapFrame.Create(p));
    using var output = File.Create(path); file.Save(output);
  }
}
