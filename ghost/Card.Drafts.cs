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
  internal bool Fields { get; set; }
  internal bool Join { get; set; }
  internal Design StyleChoice { get; private set; } = Design.Load(Design.FileFor(0));
  internal int Project { get; set; }
  internal string? LastSession { get; set; }
  internal bool Automatic { get; set; }
  internal bool CanUseModel => Provider.Length > 0 && (Provider != "ChatGPT" || Account != "");
  internal bool ShareStyle { get; set; }
  internal string Provider { get; set; } = "";
  internal bool Hosted { get; set; }
  internal Action<Draft>? Selected;
  internal Action<string>? ActionRequested;

  private void Settings(bool paused)
  {
    var heading = Label(paused ? "Vorschläge pausiert" : "Einen Schritt voraus", 22, null, true);
    heading.Margin = new(0, 15, 0, 6);
    root.Children.Add(heading);
    var explanation = Label(Hosted
      ? "Übernimm Opensky-Antworten als Entwurf oder markiere Text und wechsle die App."
      : "Markiere Text, Zahlen oder Dateien. Beim App-Wechsel liegt ein Entwurf bereit.", 14, secondary);
    explanation.LineHeight = 20;
    root.Children.Add(explanation);
    if (paused && LastSession != null)
    {
      var summary = Label(LastSession, 12, ice, true);
      summary.Margin = new(0,6,0,0);
      root.Children.Add(summary);
    }
    var box = new StackPanel();
    CheckBox Choice(string text, bool initial, Action<bool> set)
    {
      var c = new CheckBox { Content = Label(text, 13), IsChecked = initial, Margin = new(0, 6, 0, 5),
        VerticalContentAlignment = VerticalAlignment.Center };
      ((TextBlock)c.Content).MaxWidth = 303;
      c.Checked += (_, _) => set(true);
      c.Unchecked += (_, _) => set(false);
      box.Children.Add(c);
      return c;
    }
    if (Hosted && Account != "") Choice("Fertige Opensky-Antworten verwenden", Analyses, v => Analyses = v);
    Choice("Markierungen in Browser, Editor, VS Code, Outlook, Word und Explorer lesen", Extended, v => Extended = v);
    Choice("Kontext verbinden · bis zu 3 Quellen für 45 Sekunden. Opensky erhält das Entwurfsziel, keine früheren Texte.", Join, v => Join = v);
    Choice("Markierungen aus weiteren Apps lokal lesen · auch private Texte möglich", MoreApps, v => MoreApps = v);
    Choice("Leere Textfelder nach Klick ausfüllen · Inhalte werden für die Ziel-App sichtbar", Fields, v => Fields = v);
    Choice("Ausgewählte Mails in Outlook Classic lesen", ReadMail, v => ReadMail = v);
    Choice("Freie Zeiten in Outlook Classic prüfen", Availability, v => Availability = v);
    Choice("Angenommene und verworfene Abläufe lokal merken · ohne Inhalte", SaveChoices, v => SaveChoices = v);
    var profiles = new ComboBox { ItemsSource = new[] { "Standardprofil", "Projekt 1", "Projekt 2" },
      SelectedIndex = Project, Margin = new(0,3,4,8), Padding = new(6,4,6,4) };
    System.Windows.Automation.AutomationProperties.SetName(profiles, "Lernprofil");
    box.Children.Add(profiles);
    var reset = Btn("Lernprofil löschen", () => { });
    profiles.SelectionChanged += (_,_) =>
    {
      Project = profiles.SelectedIndex;
      StyleChoice = Design.Load(Design.FileFor(Project,Account));
      reset.Content = "Lernprofil löschen";
      RefreshDesign?.Invoke();
    };
    reset.Click += (_, _) => reset.Content = Preferences.Reset(Project,Account) ? "Profil gelöscht" : "Löschen fehlgeschlagen";
    box.Children.Add(reset);
    if (CanUseModel)
    {
      var connection = Label("Opensky  ·  " + Provider, 13, ice, true);
      connection.Margin = new(0, 14, 0, 0);
      root.Children.Add(connection);
      var model = Choice("Passende Textauswahl automatisch an " + Provider +
        " senden · kann Kontingent verbrauchen", Automatic, v => Automatic = v);
      box.Children.Remove(model);
      root.Children.Add(model);
    }
    else
    {
      var note = Label(Account == "" ? "ChatGPT-Profil nicht bestätigt · nur lokal" : Hosted ? "Opensky  ·  Antworten übernehmen" : "Lokal  ·  Für KI über Opensky starten", 12, ice, true);
      note.Margin = new(0, 13, 0, 0);
      root.Children.Add(note);
    }
    var consent = Label("Liest markierte Texte, Excel-Daten und Dateinamen. Du entscheidest, was eingefügt wird.", 12, secondary);
    consent.Margin = new(0, 6, 0, 5);
    root.Children.Add(consent);
    var details = new Expander { Header = Label("Quellen und Gedächtnis", 13, null, true),
      Content = new ScrollViewer { Content=box, VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
        MaxHeight=Math.Clamp(SystemParameters.WorkArea.Height-445,85,275) },
      Margin = new(0,8,0,14) };
    var styleSettings = new Expander { Header = Label("Gestaltung und Ton",13,null,true),
      Content = DesignSettings(), Margin = new(0,0,0,12) };
    System.Windows.Automation.AutomationProperties.SetName(styleSettings, "Gestaltung und Ton");
    styleSettings.Expanded += (_,_) => details.IsExpanded = false;
    details.Expanded += (_,_) => styleSettings.IsExpanded = false;
    root.Children.Add(details);
    root.Children.Add(styleSettings);
    root.Children.Add(Btn(paused ? "Fortsetzen" : "Vorschläge aktivieren", pause, true));
  }

  internal void Present(Proposal proposal, Draft choice, string body, string status, bool pending, bool improved)
  {
    Header(true);
    var route = Label(proposal.RouteText, 12, ice, true);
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
      var next = new WrapPanel { Margin = new(0, 0, -6, 5) };
      foreach (var item in proposal.Options)
      {
        var b = Btn(ShortName(item.Kind), () => Selected?.Invoke(item), item == choice);
        b.Padding = new(8, 4, 8, 4); b.Margin = new(0, 0, 5, 5); b.MinHeight = 27;
        next.Children.Add(b);
      }
      root.Children.Add(next);
    }
    var content = new TextBox { Text = body, IsReadOnly = true, TextWrapping = TextWrapping.Wrap, Foreground = Ink("#102947"),
      Background = Brushes.Transparent, BorderThickness = new(0), FontSize = 14,
      VerticalScrollBarVisibility = ScrollBarVisibility.Auto, MaxHeight = Math.Clamp(SystemParameters.WorkArea.Height-395, 100, 206) };
    TextBlock.SetLineHeight(content, 21);
    System.Windows.Automation.AutomationProperties.SetName(content, "Entwurf");
    root.Children.Add(new Border { Background = Ink("#FAFDFF"), Child = content, CornerRadius = new(12), Padding = new(10, 9, 6, 9) });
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
    if (proposal.CanInsert(choice) || proposal.CanFill(choice) || choice.Meeting != null || choice.Manifest != null) Add(actions, "Kopieren", "copy");
    if (choice.Meeting != null) Add(actions, "ICS speichern", "ics", true);
    else if (choice.Manifest != null) Add(actions, "Liste speichern", "manifest", true);
    else if (proposal.CanFill(choice)) Add(actions, "Feld ausfüllen", "fill", true);
    else if (proposal.CanInsert(choice)) Add(actions, "Einfügen →", "insert", true);
    else Add(actions, "Text kopieren", "copy", true);
    root.Children.Add(actions);
  }

  private static string ShortName(TaskKind kind) => kind switch
  {
    TaskKind.Creative => "Briefing", TaskKind.Message => "Chat",
    TaskKind.Combine => "Quellen", TaskKind.Brief => "Kurzfassung", TaskKind.Reply => "Mail", TaskKind.Tasks => "Aufgaben",
    TaskKind.Polish => "Korrektur", TaskKind.Fix => "Diagnose", TaskKind.Calendar => "Termin",
    TaskKind.Organize => "Ordner", TaskKind.Layers => "Ebenen", TaskKind.Render => "Bilder",
    TaskKind.Slides => "Folie", _=>"Notiz"
  };
}
