using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using static GhostCursor.Preview;

namespace GhostCursor;

internal sealed partial class Card
{
  private bool inSettings;
  private int ParentPage() => page switch { 3 or 6 => 2, 4 or 5 => 1, _=>0 };

  private static FrameworkElement Glyph(string name,double size)
  {
    var drawing=new Canvas{Width=24,Height=24};
    void Stroke(string path,Brush color,double weight=1.8)
    {
      drawing.Children.Add(new System.Windows.Shapes.Path
      {
        Data=Geometry.Parse(path), Stroke=color, StrokeThickness=weight,
        StrokeStartLineCap=PenLineCap.Round, StrokeEndLineCap=PenLineCap.Round, StrokeLineJoin=PenLineJoin.Round
      });
    }
    if (name=="brand")
    {
      Stroke("M12,1.8 L22.2,12 12,22.2 1.8,12 Z",Primary,3.3);
      drawing.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse("M12,7.3 L16.7,12 12,16.7 7.3,12 Z"),Fill=Primary});
    }
    else
    {
      var line=name switch
      {
        "layers"=>"M2,7 Q1,6 3,5 L11,1.6 Q12,1.2 13,1.6 L21,5 Q23,6 22,7 L13,11.3 Q12,11.8 11,11.3 Z M2,12 L11,16.2 Q12,16.8 13,16.2 L22,12 M2,17 L11,21.5 Q12,22 13,21.5 L22,17",
        "brush"=>"M8,13 C10,10 18,2 20.5,2 Q23,2 21.5,5 C20,8 14,14 11.5,16 Z M8,13 C2,12 4,18 1.8,19.5 C9,24 13,19 11,15",
        "database"=>"M3,6 A9,4 0 1 0 21,6 A9,4 0 1 0 3,6 M3,6 V18 C3,23 21,23 21,18 V6 M3,12 C3,17 21,17 21,12",
        "brain"=>"M12,5 C10,0 5,2 5,6 C1,7 1,12 3.5,13 C1,17 5,20 7,19 C9,23 12,21 12,19 Z M12,5 C14,0 19,2 19,6 C23,7 23,12 20.5,13 C23,17 19,20 17,19 C15,23 12,21 12,19 M5,6 L7,8 M19,6 L17,8 M8,12 L6,14 M16,12 L18,14",
        "style"=>"M2,7 H22 M2,17 H22 M8,4 V10 M16,14 V20",
        "profile"=>"M7,7 A5,5 0 1 0 17,7 A5,5 0 1 0 7,7 M3,22 C3,12 21,12 21,22",
        "assistant"=>"M2,5 Q2,2 5,2 H19 Q22,2 22,5 V14 Q22,17 19,17 H11 L5,22 V17 Q2,17 2,14 Z M7,8 H17 M7,12 H13",
        "back"=>"M15,4 L7,12 15,20",
        "right"=>"M8,4 L16,12 8,20",
        "up"=>"M4,15 L12,7 20,15",
        "down"=>"M4,9 L12,17 20,9",
        _=>"M5,5 L19,19 M5,19 L19,5"
      };
      bool small=name is "back" or "right" or "up" or "down" or "close";
      Stroke(line,small?Ink(name=="close"?"#37394D":"#686B7E"):TextInk,small?2.45:1.75);
    }
    return new Viewbox { Width=size,Height=size,Child=drawing,VerticalAlignment=VerticalAlignment.Center };
  }

  private Button Row(string icon,string title,string hint,string direction,Action click,bool main=false)
  {
    var b=Btn(title,click);
    b.HorizontalContentAlignment=HorizontalAlignment.Stretch;
    b.Padding=new(main?13:14,0,13,0); b.Height=main?(page==0?49:38):32;
    b.MinHeight=0; b.Background=Brushes.Transparent;
    var row=new DockPanel { LastChildFill=true };
    var arrow=Glyph(direction,main?15:12);
    arrow.Margin=new(8,0,0,0);
    DockPanel.SetDock(arrow,Dock.Right);row.Children.Add(arrow);
    if (hint.Length>0)
    {
      var note=Label(hint,12,secondary);
      note.TextWrapping=TextWrapping.NoWrap; note.TextTrimming=TextTrimming.CharacterEllipsis;
      note.MaxWidth=180; note.FontWeight=FontWeights.Normal;
      DockPanel.SetDock(note,Dock.Right); row.Children.Add(note);
    }
    var glyph=Glyph(icon,main?21:15);
    glyph.Margin=main?new(0,0,20,0):new(3,0,15,0);
    row.Children.Add(glyph);
    var label=Label(title,main?16:12.5,null,main && page!=0);
    label.FontWeight=main && page!=0 ? FontWeights.SemiBold : FontWeights.Medium;
    row.Children.Add(label);
    b.Content=row;
    void Hover()=>b.Background=b.IsKeyboardFocused||b.IsMouseOver?Ink("#181653EE"):Brushes.Transparent;
    b.MouseEnter+=(_,_)=>Hover();b.MouseLeave+=(_,_)=>Hover();
    b.GotKeyboardFocus+=(_,_)=>Hover();b.LostKeyboardFocus+=(_,_)=>Hover();
    return b;
  }

  private static Border Glass(UIElement content,Thickness margin) => new()
  {
    Child=content, Margin=margin, CornerRadius=new(13), BorderThickness=new(1),
    BorderBrush=Brushes.White, Background=new LinearGradientBrush(Ink("#C3FFFFFF").Color,Ink("#70FFFFFF").Color,18),
  };
  private static Border Rule(int left=4) => new(){Background=Divider,Height=1,Margin=new(left,0,4,0)};

  private void Home(StackPanel pane)
  {
    bool open=page!=0;
    var title=Label(paused?"Vorschläge pausiert":"Einen Schritt voraus",open?25:26);
    title.FontWeight=FontWeights.Bold; title.Margin=new(7,open?18:25,0,4);
    pane.Children.Add(title);
    var copy=Label(Hosted && Analyses && Account!=""?"Übernimm Opensky-Antworten als Entwurf, markiere Text und wechsle die App.":
      "Markiere Text, Excel-Daten oder Dateien und wechsle die App. Du entscheidest, was eingefügt wird.",15,secondary);
    copy.LineHeight=open?19:21;copy.Margin=new(7,0,3,open?16:22);
    pane.Children.Add(copy);
    if (paused && LastSession!=null) pane.Children.Add(Label(LastSession,12,ice,true));
    if (CanUseModel)
    {
      var toggle=Switch("An "+Provider+" senden","",Automatic,v=>Automatic=v);
      toggle.ToolTip="Passende Markierungen nach Aktivierung automatisch senden. Das kann Kontingent verbrauchen.";
      var notice=Label("Passende Markierungen werden automatisch gesendet. Das kann Kontingent verbrauchen.",12,secondary);
      notice.Margin=new(14,0,14,9);
      toggle.Checked+=(_,_)=>notice.Visibility=Visibility.Visible;
      toggle.Unchecked+=(_,_)=>notice.Visibility=Visibility.Collapsed;
      notice.Visibility=Automatic?Visibility.Visible:Visibility.Collapsed;
      var group=new StackPanel();
      group.Children.Add(toggle);group.Children.Add(notice);
      pane.Children.Add(Glass(group,new(0,0,0,open?12:18)));
    }
    else if (Unified)
    {
      pane.Children.Add(Glass(Row("assistant",Account==""?"Konto prüfen":"KI einrichten","","right",()=>Navigate?.Invoke("settings"),true),new(0,0,0,14)));
    }

    if (!open) pane.Children.Add(Rule());
    for (int i=1;i<=2;i++)
    {
      int current=i;
      bool expanded=page==i;
      var body=new StackPanel();
      body.Children.Add(Row(i==1?"layers":"brush",i==1?"Quellen und Gedächtnis":"Gestaltung und Ton","",
        open ? (expanded?"up":"down") : "right",()=>Page(expanded?0:current),true));
      if (expanded)
      {
        if (i==1)
        {
          var sources=new List<string>();
          if (Extended) sources.Add("Text und Dateien");
          if (ReadMail) sources.Add("Mails");
          if (Availability) sources.Add("Kalender");
          if (MoreApps) sources.Add("Apps");
          body.Children.Add(Row("database","Datenquellen",sources.Count==0?"Office":string.Join(", ",sources),"right",()=>Page(4)));
          body.Children.Add(Rule(51));
          body.Children.Add(Row("brain","Gedächtnis",SaveChoices?"Aktiv":Join?"Sitzung":"Aus","right",()=>Page(5)));
        }
        else
        {
          body.Children.Add(Row("style","Darstellung",StyleChoice.Name+" · "+StyleChoice.Points+" Punkte","right",()=>Page(6)));
          body.Children.Add(Rule(51));
          body.Children.Add(Row("profile","Profil und Skills",Project==0?"Standard":"Projekt "+Project,"right",()=>Page(3)));
        }
      }
      if (open) pane.Children.Add(Glass(body,new(0,0,0,i==1?12:0)));
      else { pane.Children.Add(body);pane.Children.Add(Rule()); }
    }
  }
}
