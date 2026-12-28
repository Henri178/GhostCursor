using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Input;
using static GhostCursor.Preview;

namespace GhostCursor;

internal sealed partial class Card
{
  internal Action<string>? Navigate;
  private static readonly Brush WellColor = Ink("#E3E7F3");
  private static readonly Brush Divider = Ink("#D8DDE9");

  private static Border Well(UIElement child,Thickness margin) => new()
  {
    Background = WellColor, CornerRadius = new(12), Margin = margin,
    Padding = new(4,1,4,1), Child = child
  };
  private Button Segment(string name, Action action,bool selected,string? hint = null)
  {
    var b=Btn(name,action,false,hint);
    b.Padding=new(4,5,4,5);
    b.Margin=new(1,0,1,0);
    b.FontSize=13;
    b.MinHeight=30;
    void Paint()
    {
      b.Background = b.IsKeyboardFocused ? Ink("#BBCCFA") :
        selected ? Brushes.White : b.IsMouseOver ? Ink("#EEF3FF") : Brushes.Transparent;
      b.Foreground=selected ? ice : secondary;
    }
    b.MouseEnter+=(_,_)=>Paint(); b.MouseLeave+=(_,_)=>Paint();
    b.GotKeyboardFocus+=(_,_)=>Paint(); b.LostKeyboardFocus+=(_,_)=>Paint();
    AutomationProperties.SetItemStatus(b,selected ? "Ausgewählt" : "");
    Paint();
    return b;
  }

  private Border Segments(string title,string[] items,int selected,Action<int> change)
  {
    var row=new UniformGrid { Rows=1, Margin=new(0,3,0,3) };
    AutomationProperties.SetName(row,title);
    for (int i=0;i<items.Length;i++)
    {
      int index=i;
      row.Children.Add(Segment(items[i],()=>change(index),i==selected));
    }
    return Well(row,new(0,6,0,12));
  }
  private TextBlock Section(string title)
  {
    var label=Label(title,13,secondary,true);
    label.Margin=new(1,8,0,1);
    return label;
  }

  // Keep the native Toggle pattern for keyboard and assistive technologies.
  private CheckBox Switch(string title,string description,bool value,Action<bool> changed)
  {
    bool main=description.Length==0;
    var control = new CheckBox { IsChecked=value, Cursor=Cursors.Hand,
      HorizontalContentAlignment=HorizontalAlignment.Stretch, Margin=main?new(15,0,12,0):new(0,0,4,0) };
    var host = new FrameworkElementFactory(typeof(ContentPresenter));
    control.Template=new ControlTemplate(typeof(CheckBox)){VisualTree=host};
    var line=new DockPanel { Background=Brushes.Transparent, Margin=main?new(1,page==0?11:8,0,page==0?11:8):new(1,9,0,9) };
    var knob=new Border { Background=Brushes.White, Width=20, Height=20, CornerRadius=new(10), Margin=new(2) };
    var track=new Border { Width=45, Height=24, CornerRadius=new(12), VerticalAlignment=VerticalAlignment.Center,
      Margin=new(12,0,0,0), Child=knob };
    DockPanel.SetDock(track,Dock.Right);
    line.Children.Add(track);
    var words=new StackPanel();
    words.Children.Add(Label(title,main?16:14,null,!main));
    var detail=Label(description,12,secondary);
    detail.Margin=new(0,3,0,0); detail.LineHeight=17;
    if (!main) words.Children.Add(detail);
    line.Children.Add(words);
    control.Content=new Border { Child=line, BorderThickness=new(0,0,0,main?0:1), BorderBrush=Divider };
    AutomationProperties.SetName(control,title);
    AutomationProperties.SetHelpText(control,description);
    void Paint()
    {
      bool on=control.IsChecked==true;
      track.Background=on ? Primary : Ink("#ACB3C6");
      knob.HorizontalAlignment=on ? HorizontalAlignment.Right : HorizontalAlignment.Left;
      line.Background=control.IsKeyboardFocused || control.IsMouseOver ? Ink("#141A4AEF") : Brushes.Transparent;
    }
    control.Checked+=(_,_)=>{Paint(); changed(true);};
    control.Unchecked+=(_,_)=>{Paint(); changed(false);};
    control.MouseEnter+=(_,_)=>Paint(); control.MouseLeave+=(_,_)=>Paint();
    control.GotKeyboardFocus+=(_,_)=>Paint(); control.LostKeyboardFocus+=(_,_)=>Paint();
    Paint();
    return control;
  }

  private int page;
  internal void ResetNavigation() { page=0; SuggestStyle=null; }
  private bool paused;
  internal void Page(int index)
  {
    page=index;
    Welcome(paused);
  }

  private void Settings(bool isPaused)
  {
    paused=isPaused;
    SuggestStyle=null;
    var pane = new StackPanel { Margin=new(1,0,1,3) };
    var scroll = new ScrollViewer { Content=pane, MaxHeight=Math.Clamp(SystemParameters.WorkArea.Height-186,140,485),
      VerticalScrollBarVisibility=ScrollBarVisibility.Auto, HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled };
    root.Children.Add(scroll);
    if (page<=2) Home(pane);
    else
    {
      string heading=page switch {3=>"Profil und Skills",4=>"Datenquellen",5=>"Gedächtnis",_=>"Gestaltung und Ton"};
      var back=Btn("‹   "+heading,()=>Page(ParentPage()),false,"Zurück");
      back.Margin=new(0,14,0,8);
      back.HorizontalAlignment=HorizontalAlignment.Left;
      pane.Children.Add(back);
    }
    if (page==4)
    {
      if (Unified)
      {
        pane.Children.Add(Row("assistant","Assistent öffnen","","right",()=>Navigate?.Invoke("assistant")));
        pane.Children.Add(Row("style","KI und Sprache",Provider,"right",()=>Navigate?.Invoke("settings")));
      }
      pane.Children.Add(Switch("Markierter Text und Dateien","Browser, Editor, VS Code, Outlook, Word und Explorer",Extended,v=>Extended=v));
      if (Hosted && Account!="") pane.Children.Add(Switch("Antworten des Assistenten","Fertige Antworten als Entwürfe verwenden.",Analyses,v=>Analyses=v));
      var items=Switch("Markierte Listeneinträge","Nur lokal · Namen von 2 bis 8 ausgewählten Einträgen in weiteren Programmen lesen.",ListItems,v=>ListItems=v);
      items.IsEnabled=MoreApps;
      pane.Children.Add(Switch("Weitere Programme","Markierungen auch aus Chat-, Notiz- und Design-Apps lokal lesen. Private Texte sind möglich.",MoreApps,v=>
      {
        MoreApps=items.IsEnabled=v;
        if (!v) items.IsChecked=false;
      }));
      pane.Children.Add(items);
      pane.Children.Add(Switch("Leere Felder ausfüllen","Nur nach Klick. Der Text wird für die Ziel-App sichtbar.",Fields,v=>Fields=v));
      pane.Children.Add(Switch("Ausgewählte Mails","Inhalte aus Outlook Classic lesen.",ReadMail,v=>ReadMail=v));
      pane.Children.Add(Switch("Verfügbarkeit","Freie Zeiten in Outlook Classic prüfen.",Availability,v=>Availability=v));
    }
    else if (page==5)
    {
      pane.Children.Add(Section("Arbeitsbereich"));
      pane.Children.Add(Projects());
      pane.Children.Add(Switch("Kontext verbinden","Bis zu drei verwandte Quellen für 45 Sekunden. Der Assistent erhält nur das Entwurfsziel.",Join,v=>Join=v));
      var learning=Switch("Aus Entscheidungen lernen",LearningPath==null ?
        "Erst nach der Anmeldung verfügbar." : "Kategorien und Häufigkeiten nur für dieses Projekt lokal speichern.",
        SaveChoices,v=>SaveChoices=v && LearningPath!=null);
      learning.IsEnabled=LearningPath!=null;
      pane.Children.Add(learning);
      ProfileReview(pane,learning);
      pane.Children.Add(Btn("Profil und Skills",()=>Page(3)));
    }
    else if (page==6) StylePane(pane);
    else if (page==3) ProfilePane(pane);
    var start=Btn(paused ? "Fortsetzen" : "Vorschläge aktivieren",pause,true);
    start.Margin=new(1,page<=2?22:14,1,0); start.MinHeight=page==0?43:38; start.FontSize=16;
    root.Children.Add(start);
  }

  private Border Projects() => Segments("Lernprofil",["Standard","Projekt 1","Projekt 2"],Project,i=>
  {
    if (Project==i) return;
    Project=i;
    LoadStyle();
    LastSession=storageNotice=null;
    Join=SaveChoices=Automatic=ShareStyle=false;
    Page(page);
  });
}
