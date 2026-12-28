using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static GhostCursor.Preview;

namespace GhostCursor;

internal sealed partial class Card
{
  internal bool Extended { get; set; } = true;
  internal bool SaveChoices { get; set; }
  internal bool ReadMail { get; set; }
  internal bool Availability { get; set; }
  internal bool Analyses { get; set; } = true;
  internal bool MoreApps { get; set; }
  internal bool ListItems { get; set; }
  internal bool Fields { get; set; }
  internal bool Join { get; set; }
  internal Design StyleChoice { get; private set; } = Design.Default;
  internal int Project { get; private set; }
  internal string? LastSession { get; set; }
  internal bool Automatic { get; set; }
  internal bool CanUseModel => Provider.Length > 0 && (Provider != "ChatGPT" || Account != "");
  internal bool ShareStyle { get; set; }
  internal string Provider { get; set; } = "";
  internal bool Hosted { get; set; }
  internal Action<Draft>? Selected;
  internal Action<string>? ActionRequested;

  internal void Present(Proposal proposal, Draft choice, string body, string status, bool pending, bool improved)
  {
    Header(true,parallel:WorkInput.Eligible(proposal));
    var linked = choice.Kind is TaskKind.Deck or TaskKind.Combine && proposal.Evidence.Length > 1;
    var route = Label(linked ? string.Join(" + ",proposal.Evidence.Select(Flow.Name)) + "  →  " +
      Flow.Name(proposal.Target.Tool) : proposal.RouteText, 12, ice, true);
    route.Margin = new(0, 12, 0, 3);
    root.Children.Add(route);
    var title = Label(choice.Title, 20, null, true);
    if (choice.Kind is TaskKind.Slides or TaskKind.Combine && StyleChoice.Look != Look.Native)
    {
      title.FontFamily = new FontFamily(StyleChoice.Font);
      title.Foreground = Ink(StyleChoice.Accent);
    }
    title.Margin = new(0, 0, 0, 9);
    root.Children.Add(title);
    if (proposal.Options.Length > 1)
    {
      var next = new WrapPanel { Margin = new(1, 4, -4, -1) };
      foreach (var item in proposal.Options)
      {
        var b = Segment(item.Format is { } kind ? NameFor(kind) :
          proposal.Tabular && item.Kind == TaskKind.Notes ? "Original" : ShortName(item.Kind), () => Selected?.Invoke(item), item == choice);
        b.Padding = new(8, 4, 8, 4); b.Margin = new(0, 0, 5, 5); b.MinHeight = 27;
        next.Children.Add(b);
      }
      root.Children.Add(Well(next,new(0,0,0,10)));
    }
    var content = new TextBox { Text = body, IsReadOnly = true, TextWrapping = TextWrapping.Wrap, Foreground = TextInk,
      Background = Brushes.Transparent, BorderThickness = new(0), FontSize = 14,
      VerticalScrollBarVisibility = ScrollBarVisibility.Auto, MaxHeight = Math.Clamp(SystemParameters.WorkArea.Height-395, 100, 206) };
    TextBlock.SetLineHeight(content, 21);
    System.Windows.Automation.AutomationProperties.SetName(content, "Entwurf");
    if (choice.Grid is { } grid && choice.Format is { } format)
    {
      var graph = new Preview(grid,format,StyleChoice) { Height=151, ClipToBounds=true };
      System.Windows.Automation.AutomationProperties.SetName(graph,"Vorschau " + NameFor(format) + " · " + grid.Title);
      var stack = new StackPanel();
      stack.Children.Add(graph);
      if (format==Idea.Table && grid.Count>5)
        stack.Children.Add(Label($"5 von {grid.Count} Zeilen · alle Werte unter Original",12,secondary));
      root.Children.Add(new Border { Background=Ink("#FAFBFF"), Child=stack, CornerRadius=new(12), Padding=new(9,12,9,8) });
    }
    else if (choice.Pages != null) root.Children.Add(PageList(choice.Pages));
    else root.Children.Add(new Border { Background = Ink("#FCFCFF"), Child = content, CornerRadius = new(12), Padding = new(10, 9, 6, 9) });
    var row = new DockPanel { Margin = new(0, 9, 0, 11) };
    void Add(DockPanel parent, string label, string action, bool primary = false)
    {
      var b = Btn(label, () => ActionRequested?.Invoke(action), primary);
      b.Margin = new(4, 0, 0, 0);
      DockPanel.SetDock(b, Dock.Right);
      parent.Children.Add(b);
    }
    if (improved) Add(row, "Original", "original");
    else if (!pending && CanUseModel && Panel.Assisted(proposal,choice)) Add(row, "Mit " + Provider.Split(' ')[0], "model");
    if (proposal.CanPreview(choice)) Add(row, "In Outlook öffnen", "outlook");
    row.Children.Add(Label(status, 12, secondary)); root.Children.Add(row);
    var actions = new DockPanel();
    var discard = Btn("Verwerfen", skip); DockPanel.SetDock(discard, Dock.Left); actions.Children.Add(discard);
    if (proposal.CanInsert(choice) || proposal.CanAddSlides(choice) || proposal.CanFill(choice) || choice.Meeting != null || choice.Manifest != null) Add(actions, "Kopieren", "copy");
    if (choice.Meeting != null) Add(actions, "ICS speichern", "ics", true);
    else if (choice.Manifest != null) Add(actions, "Liste speichern", "manifest", true);
    else if (proposal.CanFill(choice)) Add(actions, "Feld ausfüllen", "fill", true);
    else if (proposal.CanAddSlides(choice)) Add(actions, $"{choice.Pages!.Length} Folien einfügen", "slides", true);
    else if (proposal.CanInsert(choice)) Add(actions, "Einfügen →", "insert", true);
    else Add(actions, "Text kopieren", "copy", true);
    root.Children.Add(actions);
  }

  private void PlotRows(StackPanel tile,ValuePlot plot,Brush accent)
  {
    tile.Children.Add(Label(plot.Category,11,secondary,true));
    foreach(var item in plot.Rows)
    {
      var row=new Grid { Margin=new(0,4,0,3) };
      foreach(double weight in new[]{.29,.36,.35})
        row.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(weight,GridUnitType.Star) });
      var label=Label(item.Label,13,TextInk);
      label.Margin=new(0,0,5,0);
      row.Children.Add(label);
      var band=new Grid { Height=9,VerticalAlignment=VerticalAlignment.Center };
      double start=plot.Origin+Math.Min(0,item.Distance);
      double width=Math.Abs(item.Distance);
      foreach(double weight in new[]{start,width,1-start-width})
        band.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(Math.Max(0,weight),GridUnitType.Star) });
      if(width>0)
      {
        var bar=new Border { Background=item.Distance>0?accent:secondary };
        Grid.SetColumn(bar,1);
        band.Children.Add(bar);
      }
      var axis=new Border { Width=1,Height=15,Background=secondary,VerticalAlignment=VerticalAlignment.Center,
        HorizontalAlignment=plot.Origin==1?HorizontalAlignment.Right:plot.Origin==0?HorizontalAlignment.Left:HorizontalAlignment.Center };
      Grid.SetColumnSpan(axis,3);
      band.Children.Add(axis);
      Grid.SetColumn(band,1);
      row.Children.Add(band);
      var value=Label(item.Value,13,TextInk,true);
      value.Margin=new(5,0,0,0);
      value.TextAlignment=TextAlignment.Right;
      Grid.SetColumn(value,2);
      row.Children.Add(value);
      tile.Children.Add(row);
    }
  }

  private ScrollViewer PageList(SlidePage[] pages)
  {
    var stack = new StackPanel();
    var accent = Ink(StyleChoice.Accent);
    for (int i=0;i<pages.Length;i++)
    {
      var p = pages[i];
      var tile = new StackPanel();
      tile.Children.Add(Label($"{i+1:00}  /  {pages.Length:00}     {Flow.Name(p.Source)}",11,accent,true));
      var title = Label(p.Heading,17,TextInk,true);
      title.FontFamily = new FontFamily(StyleChoice.Font);
      title.Margin = new(0,7,0,4);
      tile.Children.Add(title);
      if(p.Plot!=null)PlotRows(tile,p.Plot,accent);
      if (p.Metric is string metric) tile.Children.Add(Label(metric,25,accent,true));
      int number = 0;
      foreach (string line in p.Points)
      {
        var row = new DockPanel { Margin = new(0,5,0,0) };
        if (p.Metric == null && p.Plot == null) row.Children.Add(Label($"{++number:00}    ",11,accent,true));
        row.Children.Add(Label(line,13,secondary));
        tile.Children.Add(row);
      }
      stack.Children.Add(new Border { Child=tile, CornerRadius=new(12), Margin=new(0,0,4,8),
        Background=Brushes.White, Padding=new(15,13,13,15) });
    }
    return new ScrollViewer { Content=stack, VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
      HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled, MaxHeight=Math.Clamp(SystemParameters.WorkArea.Height-386,120,295) };
  }

  private static string ShortName(TaskKind kind) => kind switch
  {
    TaskKind.ChartColumn => "Säulendiagramm", TaskKind.ChartLine => "Liniendiagramm",
    TaskKind.ChartBar => "Balkendiagramm", TaskKind.ChartTable => "Tabelle",
    TaskKind.Deck => "Folienserie",
    TaskKind.Creative => "Briefing", TaskKind.Message => "Chat",
    TaskKind.Combine => "Quellen", TaskKind.Brief => "Kurzfassung", TaskKind.Reply => "Mail", TaskKind.Tasks => "Aufgaben",
    TaskKind.Polish => "Korrektur", TaskKind.Fix => "Diagnose", TaskKind.Calendar => "Termin",
    TaskKind.Organize => "Ordner", TaskKind.Layers => "Ebenen", TaskKind.Render => "Bilder",
    TaskKind.Slides => "Folie", _=>"Notiz"
  };
}
