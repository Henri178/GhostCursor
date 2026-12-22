using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static GhostCursor.Preview;

namespace GhostCursor;

internal sealed partial class Card
{
  private Action? RefreshDesign;
  internal Action? ScanSkills;
  internal Action<string,Design?>? SuggestStyle;
  internal string? Account { get; private set; }
  internal string? LearningPath => Preferences.Scoped(Project,Account);

  internal void SetAccount(string? key)
  {
    Account = key;
    Join = Automatic = ShareStyle = false;
    MoreApps = Fields = ReadMail = Availability = false;
    Project = 0;
    SaveChoices = false;
    LastSession = null;
    StyleChoice = Design.Load(Design.FileFor(Project,Account));
    SuggestStyle = null;
  }
  private FrameworkElement DesignSettings()
  {
    var panel = new StackPanel();
    var caption = Label("",12,secondary);
    caption.Margin = new(0,4,0,6);
    panel.Children.Add(caption);
    ComboBox Select(string name,string[] items)
    {
      var box = new ComboBox { ItemsSource = items, Margin = new(0,0,4,5), Padding = new(6,4,6,4) };
      System.Windows.Automation.AutomationProperties.SetName(box,name);
      panel.Children.Add(box);
      return box;
    }
    var look = Select("Gestaltung",["Office · Standard","Editorial · Petrol und Georgia","Studio · Violett und Aptos"]);
    var limit = Select("Kernaussagen",["Bis zu 3 Kernaussagen","Bis zu 4 Kernaussagen","Bis zu 5 Kernaussagen"]);
    var tone = Select("Ton der Mail",["Persönlich · Hallo","Förmlich · Guten Tag"]);
    var sample = Label("",17,null,true);
    panel.Children.Add(new Border { Background = Brushes.White, CornerRadius = new(8),
      Padding = new(10,6,10,6), Child = sample, Margin = new(0,0,4,6) });
    bool loading = false;
    void Display(bool ok)
    {
      caption.Text = (Account is { Length: 64 } ? "ChatGPT · " : "") + (Project == 0 ? "Standardprofil" : "Projekt " + Project) +
        (ok ? " · lokal gespeichert" : " · nur für diese Sitzung");
      sample.Text = StyleChoice.Greet + "  ·  " + StyleChoice.Points + " Kernaussagen";
      sample.Foreground = Ink(StyleChoice.Accent);
      sample.FontFamily = new FontFamily(StyleChoice.Font);
    }
    var info = Label("",12,secondary);
    info.Margin = new(0,5,0,5);
    Design? suggested = null;
    var confirm = Btn("Vorschlag übernehmen", () =>
    {
      if (suggested == null) return;
      StyleChoice = suggested;
      RefreshDesign?.Invoke();
      Display(StyleChoice.Save(Design.FileFor(Project,Account)));
    },true);
    confirm.Visibility = Visibility.Collapsed;
    SuggestStyle = (message,candidate) =>
    {
      suggested = candidate;
      info.Text = message + (candidate == null ? "" : $"\n{candidate.Name} · {candidate.Points} Punkte · {candidate.Greet}");
      confirm.Visibility = candidate == null ? Visibility.Collapsed : Visibility.Visible;
      if (message.Length > 0) Dispatcher.InvokeAsync(() => (candidate == null ? (FrameworkElement)info : confirm).BringIntoView());
    };
    RefreshDesign = () =>
    {
      SuggestStyle("",null);
      loading = true;
      look.SelectedIndex = (int)StyleChoice.Look;
      limit.SelectedIndex = StyleChoice.Points - 3;
      tone.SelectedIndex = StyleChoice.Formal ? 1 : 0;
      Display(LearningPath != null);
      loading = false;
    };
    void Update(object sender,SelectionChangedEventArgs args)
    {
      if (loading) return;
      SuggestStyle("",null);
      StyleChoice = new((Look)look.SelectedIndex,limit.SelectedIndex + 3,tone.SelectedIndex == 1);
      Display(StyleChoice.Save(Design.FileFor(Project,Account)));
    }
    look.SelectionChanged += Update;
    limit.SelectionChanged += Update;
    tone.SelectionChanged += Update;
    if (CanUseModel)
    {
      var text = Label("Stil, Punktzahl und Mailton bei KI-Entwürfen an " + Provider + " senden",13);
      text.MaxWidth = 294;
      var send = new CheckBox { Content = text, IsChecked = ShareStyle, Margin = new(0,5,0,9) };
      System.Windows.Automation.AutomationProperties.SetName(send,"Stil bei KI-Entwürfen verwenden");
      send.Checked += (_,_) => ShareStyle = true;
      send.Unchecked += (_,_) => ShareStyle = false;
      panel.Children.Add(send);
    }
    if (Hosted && Provider == "ChatGPT")
    {
      var scan = Btn("Meine Codex-Skills prüfen", () =>
      {
        SuggestStyle("Aktive Skills werden geprüft …",null);
        ScanSkills?.Invoke();
      });
      panel.Children.Add(scan);
      panel.Children.Add(Label("Liest Namen und Beschreibungen. Keine Chats oder Skill-Ausführung.",12,secondary));
    }
    var input = new TextBox { MaxLength = 2048, TextWrapping = TextWrapping.Wrap, AcceptsReturn = true,
      MaxHeight = 82, MinHeight = 40, Padding = new(6), VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
      Margin = new(0,6,4,5), IsUndoEnabled = false };
    System.Windows.Automation.AutomationProperties.SetName(input,"Eigene Gestaltungswünsche");
    panel.Children.Add(Label("Oder Vorlieben aus ChatGPT einfügen, z. B. „Stil = Studio, maximal 3 Punkte, Ton = formal“.",12,secondary));
    panel.Children.Add(input);
    panel.Children.Add(Btn("Text lokal auswerten",() =>
    {
      var candidate = Design.Parse(input.Text,StyleChoice);
      input.Clear();
      SuggestStyle(candidate == null ? "Keine eindeutigen Vorgaben gefunden." : "Vorschau",candidate);
    }));
    panel.Children.Add(info);
    panel.Children.Add(confirm);
    var clear = Btn("Gestaltung zurücksetzen", () =>
    {
      StyleChoice = Design.Default;
      RefreshDesign();
      Display(StyleChoice.Save(Design.FileFor(Project,Account)));
    });
    panel.Children.Add(clear);
    RefreshDesign();
    return new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
      MaxHeight = Math.Clamp(SystemParameters.WorkArea.Height - 420, 85, 270) };
  }
}
