using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace GhostCursor;

internal sealed class Preview(Selection data, Idea style, Design? design = null) : FrameworkElement
{
  internal static SolidColorBrush Ink(string hex)
  {
    var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
    brush.Freeze();
    return brush;
  }
  internal static System.Windows.Media.Imaging.BitmapSource Prepare(Selection data, Idea style, Design? design = null)
  {
    var graph = new Preview(data, style, design) { Width = 338, Height = 151, ClipToBounds = true };
    graph.Measure(new Size(338, 151));
    graph.Arrange(new Rect(0, 0, 338, 151));
    graph.UpdateLayout();
    var image = new System.Windows.Media.Imaging.RenderTargetBitmap(676, 302, 192, 192, PixelFormats.Pbgra32);
    image.Render(graph);
    image.Freeze();
    return image;
  }
  private readonly Brush[] Colors = [Ink(design?.Look switch
    { Look.Editorial => "#7EE3D1", Look.Studio => "#BCAAFF", _ => "#66D7FF" }), Ink("#FFC861"), Ink("#4FE0B0"), Ink("#DF9CFF"), Ink("#FF8D85")];
  private static readonly Brush Soft = Ink("#B9CCE8"), Line = Ink("#30466C");
  protected override void OnRender(DrawingContext dc)
  {
    double w = ActualWidth, h = ActualHeight;
    if (w < 120 || h < 80) return;
    void Text(string s, double x, double y, double max, Brush ink, bool right = false, double size = 11)
    {
      var t = new FormattedText(s, CultureInfo.GetCultureInfo("de-DE"), FlowDirection.LeftToRight,
          new Typeface("Segoe UI"), size, ink, VisualTreeHelper.GetDpi(this).PixelsPerDip)
      {
        MaxTextWidth = Math.Max(1, max),
        MaxLineCount = 1,
        Trimming = TextTrimming.CharacterEllipsis,
        TextAlignment = right ? TextAlignment.Right : TextAlignment.Left
      };
      dc.DrawText(t, new(x, y));
    }
    var rule = new Pen(Line, 1);
    if (style == Idea.Points)
    {
      for (int i = 0; i < Math.Min(5, data.Count); i++)
      {
        dc.DrawEllipse(Colors[0], null, new(6, 14 + 27 * i), 3, 3);
        Text(data.Labels[i], 20, 4 + 27 * i, w - 24, Brushes.White, false, 13);
      }
      return;
    }
    if (style == Idea.Table)
    {
      double width = w / (data.Series + 1);
      for (int j = 0; j <= data.Series; j++)
      {
        Text(j == 0 ? "Kategorie" : data.Keys[j - 1], width * j, 0, width - 4, Colors[0], j > 0, 12);
        for (int i = 0; i < Math.Min(data.Count, 5); i++)
        {
          Text(j == 0 ? data.Labels[i] : data.Format(data.Values[i, j - 1]), width * j, 27 + 23 * i, width - 4, Brushes.White, j > 0, 12);
        }
      }
      dc.DrawLine(rule, new(0, 22), new(w, 22));
      return;
    }
    if (data.Series > 1)
    {
      for (int j = 0; j < data.Series; j++) Text("●  " + data.Keys[j], j * w / data.Series, h - 16, w / data.Series - 4, Colors[j]);
      h -= 21;
    }
    bool bar = style == Idea.Bar;
    double min = Math.Min(0, data.Values.Cast<double>().Min());
    double max = Math.Max(0, data.Values.Cast<double>().Max());
    if (max == min) max = min + 1;
    double left = bar ? 94 : 51, span = w - left - 8, bottom = h - 23, top = 12;
    double X(double n) => left + (n - min) / (max - min) * span;
    double Y(double n) => bottom - (n - min) / (max - min) * (bottom - top);
    for (int i = 0; i <= 2; i++)
    {
      double n = min + (max - min) * i / 2;
      if (bar)
      {
        dc.DrawLine(rule, new(X(n), 4), new(X(n), bottom));
        Text(data.Format(n), X(n) - 46, bottom + 3, 52, Soft, true);
      }
      else
      {
        dc.DrawLine(rule, new(left, Y(n)), new(w - 2, Y(n)));
        Text(data.Format(n), 0, Y(n) - 8, left - 8, Soft, true);
      }
    }
    double step = (bar ? bottom - 4 : span) / data.Count;
    int skip = Math.Max(1, (int)Math.Ceiling((bar ? 15 : 49) / step));
    for (int j = 0; j < data.Series; j++)
    {
      Point? previous = null;
      for (int i = 0; i < data.Count; i++)
      {
        double point = (i + 0.5) * step, n = data.Values[i, j], thickness = step * 0.68 / data.Series;
        double shift = (j - data.Series / 2d) * thickness;
        var brush = Colors[j];
        if (i % skip == 0 && j == 0)
        {
          if (bar) Text(data.Labels[i], 0, point - 4, left - 9, Soft);
          else Text(data.Labels[i], Math.Clamp(left + point - 18, left, w - 45), bottom + 5, Math.Max(40, step * skip - 3), Soft);
        }
        if (bar) dc.DrawRectangle(brush, null, new Rect(Math.Min(X(0), X(n)), 4 + point + shift, Math.Abs(X(n) - X(0)), thickness));
        else if (style == Idea.Column) dc.DrawRectangle(brush, null, new Rect(left + point + shift, Math.Min(Y(0), Y(n)), thickness, Math.Abs(Y(n) - Y(0))));
        else
        {
          Point p = new(left + point, Y(n));
          if (previous is { } old) dc.DrawLine(new Pen(brush, 2.4), old, p);
          dc.DrawEllipse(brush, null, p, 3, 3);
          previous = p;
        }
      }
    }
  }
}
