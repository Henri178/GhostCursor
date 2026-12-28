using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using static GhostCursor.Preview;

namespace GhostCursor;

internal sealed partial class Card
{
  internal Action? OpenParallel,AddJob;
  internal Action<ParallelJob>? SwitchJob;
  internal Action<string>? ParallelCommand;
  private Button? parallelBadge;
  private string? pinned;
  private Action? updateParallel;
  private TextBlock? parallelMessage;
  private Button? slideReview;
  internal bool OverSlideReview=>slideReview?.IsMouseOver==true;
  internal void Badge(string? state)
  {
    pinned=state;
    if(parallelBadge!=null && state!=null) parallelBadge.Content=state;
  }
  internal void ParallelStatus(string text)
  {
    if(parallelMessage!=null) parallelMessage.Text=text;
    updateParallel?.Invoke();
  }
  private void AddParallel(DockPanel row, bool allow)
  {
    parallelBadge=null;
    if(OpenParallel==null || !allow && pinned==null) return;
    if(pinned!=null && allow)
    {
      var add=Btn("+",()=>AddJob?.Invoke(),false,"Weitere Auswahl festhalten");
      add.Margin=new(0,0,6,0);
      DockPanel.SetDock(add,Dock.Right);
      row.Children.Add(add);
    }
    var chip=Btn(pinned??"Parallel",()=>OpenParallel?.Invoke(),false,
      pinned==null?"Parallel vorbereiten":"Parallele Arbeit öffnen");
    chip.ToolTip=pinned==null?"Auswahl lokal festhalten und weitere Entwürfe vorbereiten":"Festgehaltene Entwürfe öffnen";
    chip.Margin=new(0,0,6,0);
    chip.Foreground=ice;
    DockPanel.SetDock(chip,Dock.Right);
    row.Children.Add(chip);
    parallelBadge=chip;
  }

  internal void Studio(ParallelPlan plan,string status,List<ParallelJob>? jobs=null)
  {
    Header(true,studio:true);
    Width=Math.Min(504,SystemParameters.WorkArea.Width-24);
    var surface=new StackPanel();
    var scroll=new ScrollViewer {Content=surface,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
      HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,MaxHeight=Math.Max(180,SystemParameters.WorkArea.Height-182)};
    root.Children.Add(scroll);
    var title=Label("Parallel arbeiten",25,null,true);
    title.Margin=new(2,17,0,1);
    surface.Children.Add(title);
    string sources=string.Join(" + ",plan.Input.Sources.Select(s=>Flow.Name(s.App)));
    var source=Label(sources+"   ·   "+plan.Input.Style.Name+"   ·   Bis zur Pause",12,secondary);
    source.Margin=new(3,3,0,10);
    surface.Children.Add(source);
    var job=jobs?.Single(j=>j.Plan==plan);
    if(jobs?.Count>1)
    {
      var switcher=new WrapPanel();
      foreach(var other in jobs)
      {
        string name=other.Number+" · "+Flow.Name(other.Plan.Input.Sources[0].App);
        var button=Segment(name,()=>SwitchJob?.Invoke(other),other==job);
        button.Padding=new(10,5,10,5);
        button.Margin=new(1,2,1,6);
        button.ToolTip=other.Status;
        switcher.Children.Add(button);
      }
      surface.Children.Add(switcher);
    }
    StackPanel? parked=null;
    if(job?.Parked is {} pending)
    {
      parked=new StackPanel();
      parked.Children.Add(Label(pending.Review.Label,13,secondary));
      var row=new WrapPanel {Margin=new(0,4,0,9)};
      row.Children.Add(Btn("Ziel wieder anzeigen",()=>ParallelCommand?.Invoke("resume")));
      row.Children.Add(Btn("Ziel verwerfen",()=>ParallelCommand?.Invoke("unpark")));
      parked.Children.Add(row);
      surface.Children.Add(parked);
    }
    void RecheckTarget()
    {
      if(job?.Parked is not {} held || held.Current(plan))return;
      job.Parked=null;
      if(parked!=null)parked.Visibility=Visibility.Collapsed;
      job.Status="Text geändert · Ziel erneut prüfen";
      if(parallelMessage!=null)parallelMessage.Text=job.Status;
    }
    var tabs=new WrapPanel();
    int tabCount=0,sourceCount=0;
    void RefreshTabs()
    {
      foreach(var item in plan.Items.Skip(tabCount))
      {
        tabCount++;
        string name=item.Name=="Fundstellen"?item.Name+" "+(++sourceCount):item.Name;
        var tab=Segment(name,()=>{plan.Choose(item);ParallelCommand?.Invoke("show");},plan.Current==item);
        tab.Padding=new(10,5,10,5);tab.Margin=new(1,2,1,2);
        tabs.Children.Add(tab);
      }
    }
    RefreshTabs();
    surface.Children.Add(Well(tabs,new(0,0,0,11)));
    var itemNow=plan.Current;
    if(itemNow.Pages!=null) {
      var pages=PageList(itemNow.Pages);
      pages.MaxHeight=192;
      surface.Children.Add(pages);
      var review=slideReview=Btn("Einfügestelle in PowerPoint prüfen",()=>ParallelCommand?.Invoke("review"));
      review.Focusable=false;
      review.Foreground=ice;
      review.Margin=new(0,6,0,0);
      surface.Children.Add(review);
    }
    else
    {
      var preview=new TextBox {Text=plan.ForExport.Body,IsReadOnly=!plan.CanRevise || plan.ShowingOriginal,FontSize=14,
        MaxLength=4000,AcceptsReturn=plan.CanRevise,
        Background=Brushes.Transparent,Foreground=TextInk,BorderThickness=new(0),
        TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
        MaxHeight=182,MinHeight=80};
      AutomationProperties.SetName(preview,"Paralleler Entwurf");
      surface.Children.Add(new Border {Background=Brushes.White,Child=preview,Padding=new(14,11,13,12),CornerRadius=new(13)});
      var review=slideReview=Btn("Textziel prüfen",()=>ParallelCommand?.Invoke("text"));
      review.Focusable=false;
      review.Foreground=ice;
      review.Margin=new(0,6,0,0);
      review.ToolTip="Leeren Word-Absatz oder Excel-Zelle wählen. Für Mail Outlook öffnen.";
      surface.Children.Add(review);
      if(plan.CanRevise)
      {
        var editRow=new DockPanel {Margin=new(2,5,0,0)};
        var counter=Label("",12,secondary);
        counter.VerticalAlignment=VerticalAlignment.Center;
        bool swapping=false;
        Button compare=null!;
        compare=Btn("",()=>{
          if(!ReferenceEquals(itemNow,plan.Current) || !plan.HasEdit)return;
          plan.ToggleOriginal();
          swapping=true;
          try
          {
            preview.IsUndoEnabled=false;
            preview.Text=plan.ForExport.Body;
            preview.IsReadOnly=plan.ShowingOriginal;
          }
          finally { preview.IsUndoEnabled=true;swapping=false; }
          RecheckTarget();
          UpdateEdit();
        });
        compare.Name="CompareDraft";
        compare.Margin=new(6,0,0,0);
        compare.ToolTip="Die sichtbare Fassung wird für Vorschau und Export verwendet. Beide Fassungen bleiben erhalten.";
        DockPanel.SetDock(compare,Dock.Right);
        editRow.Children.Add(compare);
        editRow.Children.Add(counter);
        void UpdateEdit()
        {
          int n=preview.Text.ReplaceLineEndings("\n").Length;
          bool longMail=itemNow.Kind==TaskKind.Reply && n>1100;
          counter.Text=n+" Zeichen · "+(plan.ShowingOriginal?"Ursprüngliche Fassung":
            longMail?"Über 1.100 Zeichen. Hier kürzen.":plan.HasEdit?"Deine Fassung":"Hier direkt bearbeiten");
          counter.Foreground=longMail?Ink("#904409"):secondary;
          string name=plan.ShowingOriginal?"Meine Fassung zeigen":"Ursprung zeigen";
          compare.Content=name;
          AutomationProperties.SetName(compare,name);
          compare.Visibility=plan.HasEdit?Visibility.Visible:Visibility.Collapsed;
          AutomationProperties.SetName(preview,plan.ShowingOriginal?"Ursprüngliche Fassung":
            ReferenceEquals(itemNow,plan.Variant)?"KI-Entwurf bearbeiten":itemNow.Name+" bearbeiten");
        }
        preview.TextChanged+=(_,_)=>{
          if(swapping || !ReferenceEquals(itemNow,plan.Current))return;
          plan.Revise(preview.Text);
          RecheckTarget();
          UpdateEdit();
        };
        UpdateEdit();
        surface.Children.Add(editRow);
      }
    }
    var actions=new DockPanel {Margin=new(1,9,0,8)};
    surface.Children.Add(actions);
    var model=Btn("",()=>ParallelCommand?.Invoke(plan.Waiting!=null?"cancel":plan.Variant!=null?"variant":"ask"));
    model.Foreground=ice; model.Margin=new(7,0,0,0);
    DockPanel.SetDock(model,Dock.Right);
    actions.Children.Add(model);
    parallelMessage=Label(status,12,secondary);
    actions.Children.Add(parallelMessage);
    Button? search=null;
    TextBox? query=null;
    if(job!=null)
    {
      var section=new Expander {Header="Literatur · Europe PMC und PubMed",Margin=new(1,2,1,10),FontSize=13};
      var stack=new StackPanel();
      stack.Children.Add(Label("Europe PMC erhält die Suchwörter, PubMed nur öffentliche Artikelnummern. Bei einem kurzen Ausfall wiederholt GhostCursor den betroffenen Abruf einmal.",13,secondary));
      var row=new DockPanel {Margin=new(0,6,0,0)};
      search=Btn("Suchen",()=>ParallelCommand?.Invoke("search"));
      DockPanel.SetDock(search,Dock.Right);
      row.Children.Add(search);
      query=new TextBox {Text=job.Query,MaxLength=80,Padding=new(6),Margin=new(0,0,6,0)};
      AutomationProperties.SetName(query,"Öffentliche Suchwörter für Europe PMC");
      query.TextChanged+=(_,_)=>job.Query=query.Text;
      row.Children.Add(query);
      stack.Children.Add(row);
      section.Content=stack;
      surface.Children.Add(section);
    }
    updateParallel=()=>
    {
      RefreshTabs();
      if(parked!=null && job?.Parked==null)parked.Visibility=Visibility.Collapsed;
      if(search!=null && query!=null)
      {
        search.Content=job?.Search!=null?"Stoppen":"Suchen";
        AutomationProperties.SetName(search,(string)search.Content);
        query.IsReadOnly=job?.Search!=null;
      }
      string action=plan.Waiting!=null?"KI stoppen":plan.Variant!=null?"KI-Entwurf":"Mit "+Provider;
      model.Visibility=plan.Waiting!=null || plan.Variant!=null && itemNow!=plan.Variant ||
        plan.CanAsk && CanUseModel && Hosted ? Visibility.Visible : Visibility.Collapsed;
      model.Content=action;
      AutomationProperties.SetName(model,action);
      model.ToolTip=plan.Waiting!=null || plan.Variant!=null ? action :
        "Nur den festgehaltenen Originaltext an "+Provider+" senden. Dein Beitrag bleibt lokal.";
    };
    updateParallel();
    var block=new StackPanel();
    block.Children.Add(Label("Dein Beitrag",13,ice,true));
    var own=new TextBox {Text=plan.Note,FontSize=14,MinHeight=42,MaxHeight=82,MaxLength=420,
      VerticalScrollBarVisibility=ScrollBarVisibility.Auto,TextWrapping=TextWrapping.Wrap,
      Background=Brushes.Transparent,Foreground=TextInk,BorderThickness=new(0),AcceptsReturn=true,
      Margin=new(0,5,0,3)};
    AutomationProperties.SetName(own,"Dein Beitrag zum Entwurf");
    own.TextChanged+=(_,_)=>{plan.Note=own.Text;RecheckTarget();};
    block.Children.Add(own);
    block.Children.Add(Label("Ergänzt die Ausgabe und erscheint vor dem Einfügen in der Vorschau.",12,secondary));
    surface.Children.Add(new Border {Child=block,Padding=new(14,10,14,10),Background=Brushes.White,CornerRadius=new(14)});
    var bottom=new DockPanel {Margin=new(0,13,0,0)};
    var clear=Btn("Löschen",()=>ParallelCommand?.Invoke("forget"),false,"Parallele Arbeit löschen");
    var back=Btn("Im Hintergrund",()=>ParallelCommand?.Invoke("back"));
    foreach(var b in new[]{clear,back}) { b.Margin=new(0,0,6,0); bottom.Children.Add(b); }
    bottom.Children.Add(Btn(itemNow.Extension==".pptx"?"PowerPoint speichern":"Speichern unter …",()=>ParallelCommand?.Invoke("save"),true));
    root.Children.Add(bottom);
  }

  private Action<nint>? sideWrite;
  internal void ClearSideWrite()=>sideWrite=null;
  internal void RefreshSideWrite(nint handle)=>sideWrite?.Invoke(handle);
  internal void ReviewText(TextReview review,Action accept,Action discard,Action? park=null,Action<ForegroundPartner>? beside=null)
  {
    Header(true,studio:true);
    Width=Math.Min(504,SystemParameters.WorkArea.Width-24);
    var content=new StackPanel();
    root.Children.Add(new ScrollViewer {Content=content,MaxHeight=Math.Max(160,SystemParameters.WorkArea.Height-170),
      VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
    var title=Label(review.Label,16,ice,true);
    title.Margin=new(0,12,0,10);
    content.Children.Add(title);
    content.Children.Add(new Border {Background=Brushes.White,Padding=new(14),CornerRadius=new(13),
      Child=Label(review.Body,14)});
    var hint=Label(review.MoveAway?"Wähle im Zieldokument eine andere Stelle. Du kannst dann in einer anderen Office-App, im Browser oder im Texteditor weiterarbeiten. Die Vorschau gilt zwei Minuten.":
      "Die Vorschau gilt zwei Minuten.",13,secondary);
    hint.Margin=new(0,9,0,12);
    content.Children.Add(hint);
    if(park!=null && beside!=null && review.OtherApp is {} app)
    {
      var options=new DockPanel {Margin=new(0,0,0,6)};
      var hold=Btn("Ziel parken",park);
      hold.Focusable=false;
      hold.Margin=new(0,0,6,0);
      options.Children.Add(hold);
      ForegroundPartner? other=null;
      var side=Btn(app=="WINWORD"?"Nebenbei in Word":"Nebenbei in Excel",()=>
      {
        if(other?.Current(app)==true)beside(other);
      });
      side.Focusable=false;
      side.ToolTip="Das andere Programm muss beim Einfügen im Vordergrund bleiben.";
      options.Children.Add(side);
      sideWrite=handle=>
      {
        other=ForegroundPartner.Capture(handle);
        side.IsEnabled=other?.Allows(app)==true;
      };
      sideWrite(OfficeWindow.GetForegroundWindow());
      root.Children.Add(options);
    }
    var row=new DockPanel();
    var cancel=Btn("Verwerfen",discard);
    cancel.Margin=new(0,0,6,0);
    row.Children.Add(cancel);
    var confirm=Btn(review.Action,accept,true);
    cancel.Focusable=confirm.Focusable=false;
    row.Children.Add(confirm);
    root.Children.Add(row);
  }

  internal void ReviewPlacement(SlideReview review,Action acceptReview,Action discardReview)
  {
    Header(true,studio:true);
    var dest=review.Anchor.After;
    string file=System.IO.Path.GetFileName(dest.Document);
    if(file.Length>46)file=file[..20]+"…"+file[^23..];
    var route=Label("PowerPoint   ·   "+file,12,ice,true);
    route.Margin=new(0,12,0,3);
    root.Children.Add(route);
    var title=Label($"Nach Folie {dest.Index} einfügen",20,null,true);
    title.Margin=new(0,0,0,9);
    root.Children.Add(title);
    var pages=review.Draft.Pages!;
    root.Children.Add(PageList(pages));
    var hint=Label("Du kannst auf einer anderen Folie weiterarbeiten. Diese Stelle bleibt zwei Minuten vorgemerkt.",12,secondary);
    hint.Margin=new(0,8,0,12);
    root.Children.Add(hint);
    var actions=new DockPanel();
    var discard=Btn("Verwerfen",discardReview);
    discard.Focusable=false;
    discard.Margin=new(0,0,6,0);
    actions.Children.Add(discard);
    var confirm=Btn(pages.Length==1?"1 Folie einfügen":$"{pages.Length} Folien einfügen",acceptReview,true);
    confirm.Focusable=false;
    actions.Children.Add(confirm);
    root.Children.Add(actions);
  }
}
