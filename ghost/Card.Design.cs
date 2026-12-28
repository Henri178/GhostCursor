using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static GhostCursor.Preview;

namespace GhostCursor;

internal sealed partial class Card
{
  private string? storageNotice;
  internal Action? ScanSkills;
  internal Action<string,Design?>? SuggestStyle;
  internal string? Account { get; private set; }
  private readonly Func<int,string?,string?> profilePath;
  internal string? LearningPath => profilePath(Project,Account);
  private ProfileFile? styleFile;
  private void LoadStyle()=>StyleChoice=Design.Load(LearningPath is string path?path+".design":null,out styleFile);

  internal void SetAccount(string? key)
  {
    Account = key==null || Preferences.Scoped(0,key)!=null ? key : "";
    storageNotice=null;
    page=0;
    Join = Automatic = ShareStyle = false;
    MoreApps = ListItems = Fields = ReadMail = Availability = false;
    Project = 0;
    SaveChoices = false;
    LastSession = null;
    LoadStyle();
    SuggestStyle = null;
  }
  private void ChangeDesign(Design next)
  {
    StyleChoice=next;
    storageNotice=next.SaveTo(styleFile) ? "Lokal gespeichert" : "Nur für diese Sitzung";
    Page(6);
  }

  private void StylePane(StackPanel pane)
  {
    var sample=new StackPanel();
    var foreground=Ink(StyleChoice.Accent);
    var face=new FontFamily(StyleChoice.Font);
    var name=Label(StyleChoice.Look==Look.Native ? "Office   /   Diagramme in den Farben der Präsentation" :
      StyleChoice.Name+"   /   "+StyleChoice.Font,12,foreground,true);
    sample.Children.Add(name);
    var lead=Label("Quartalsbericht",22,foreground,true);
    lead.FontFamily=face; lead.Margin=new(0,5,0,6);
    sample.Children.Add(lead);
    var bars=new StackPanel { Orientation=Orientation.Horizontal };
    foreach (var color in StyleChoice.Palette)
      bars.Children.Add(new Border { Background=new SolidColorBrush(Color.FromRgb((byte)color,(byte)(color>>8),(byte)(color>>16))),
        Width=43,Height=6,CornerRadius=new(3),Margin=new(0,0,4,0) });
    sample.Children.Add(bars);
    pane.Children.Add(new Border { Child=sample,Padding=new(16,12,16,14),CornerRadius=new(12),
      Background=Ink("#F6FAFF"),Margin=new(0,5,0,4) });
    pane.Children.Add(Segments("Gestaltung",["Office","Editorial","Studio"],(int)StyleChoice.Look,
      i=>ChangeDesign(StyleChoice with {Look=(Look)i})));
    pane.Children.Add(Section("Kernaussagen pro Entwurf"));
    pane.Children.Add(Segments("Kernaussagen",["Bis zu 3","Bis zu 4","Bis zu 5"],StyleChoice.Points-3,
      i=>ChangeDesign(StyleChoice with {Points=i+3})));
    pane.Children.Add(Section("Anrede in Mails"));
    pane.Children.Add(Segments("Ton der Mail",["Persönlich · Hallo","Förmlich · Guten Tag"],StyleChoice.Formal?1:0,
      i=>ChangeDesign(StyleChoice with {Formal=i==1})));
    if (CanUseModel) pane.Children.Add(Switch("Stil bei KI-Entwürfen verwenden",
      "Stil, Umfang und Mailton an "+Provider+" senden.",ShareStyle,v=>ShareStyle=v));
    if (storageNotice!=null) pane.Children.Add(Label(storageNotice,12,ice));
  }

  private void ProfilePane(StackPanel panel)
  {
    panel.Children.Add(Section("Arbeitsbereich"));
    panel.Children.Add(Projects());
    var info=Label("",13,ice);
    info.Margin=new(0,6,0,6);
    Design? suggested=null;
    var confirm=Btn("Vorschlag übernehmen",()=>{ if (suggested!=null) ChangeDesign(suggested); },true);
    confirm.Visibility=Visibility.Collapsed;
    SuggestStyle=(message,candidate)=>
    {
      suggested=candidate;
      info.Text=message+(candidate==null ? "" : $"\n{candidate.Name} · {candidate.Points} Punkte · {candidate.Greet}");
      confirm.Visibility=candidate==null?Visibility.Collapsed:Visibility.Visible;
      if (message.Length>0) Dispatcher.InvokeAsync(()=>(candidate==null?(FrameworkElement)info:confirm).BringIntoView());
    };
    if (Hosted && Provider=="ChatGPT" && Account!="")
    {
      panel.Children.Add(Btn("Meine Codex-Skills prüfen",()=>
      {
        SuggestStyle("Aktive Skills werden geprüft …",null);
        ScanSkills?.Invoke();
      }));
      panel.Children.Add(Label("Nur Namen und Beschreibungen. Keine Chats oder Skill-Ausführung.",12,secondary));
    }
    panel.Children.Add(Section("Vorlieben aus ChatGPT"));
    panel.Children.Add(Label("Beispiel · Stil = Studio, maximal 3 Punkte, Ton = Sie",12,secondary));
    var input=new TextBox { MaxLength=2048, TextWrapping=TextWrapping.Wrap, AcceptsReturn=true,
      MaxHeight=70, MinHeight=42, Padding=new(6), VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
      IsUndoEnabled=false, Foreground=TextInk, CaretBrush=TextInk, Background=Brushes.Transparent, BorderThickness=new(0) };
    System.Windows.Automation.AutomationProperties.SetName(input,"Eigene Gestaltungswünsche");
    panel.Children.Add(Well(input,new(0,6,0,6)));
    panel.Children.Add(Btn("Text lokal auswerten",()=>
    {
      var candidate=Design.Parse(input.Text,StyleChoice);
      input.Clear();
      SuggestStyle(candidate==null?"Keine eindeutigen Vorgaben gefunden.":"Vorschau",candidate);
    }));
    panel.Children.Add(info);
    panel.Children.Add(confirm);
    var clear=Btn("Gestaltung zurücksetzen",()=>ChangeDesign(Design.Default));
    clear.Margin=new(0,6,0,6);
    panel.Children.Add(clear);
    ProfileReview(panel);
  }
}
