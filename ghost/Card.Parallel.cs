using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using static GhostCursor.Preview;

namespace GhostCursor;

internal sealed partial class Card
{
  internal Action? OpenParallel;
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
    var chip=Btn(pinned??"Parallel",()=>OpenParallel?.Invoke(),false,
      pinned==null?"Parallel vorbereiten":"Parallele Arbeit öffnen");
    chip.ToolTip=pinned==null?"Auswahl lokal festhalten und weitere Entwürfe vorbereiten":"Festgehaltene Entwürfe öffnen";
    chip.Margin=new(0,0,6,0);
    chip.Foreground=ice;
    DockPanel.SetDock(chip,Dock.Right);
    row.Children.Add(chip);
    parallelBadge=chip;
  }

  internal void Studio(ParallelPlan plan,string status)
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
    var tabs=new WrapPanel();
    foreach(var item in plan.Items)
    {
      var tab=Segment(item.Name,()=>{plan.Choose(item);ParallelCommand?.Invoke("show");},plan.Current==item);
      tab.Padding=new(10,5,10,5);tab.Margin=new(1,2,1,2);
      tabs.Children.Add(tab);
    }
    surface.Children.Add(Well(tabs,new(0,0,0,11)));
    var itemNow=plan.Current;
    slideReview=null;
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
      var preview=new TextBox {Text=plan.ForExport.Body,IsReadOnly=!plan.CanRevise,FontSize=14,
        MaxLength=4000,AcceptsReturn=plan.CanRevise,
        Background=Brushes.Transparent,Foreground=TextInk,BorderThickness=new(0),
        TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
        MaxHeight=182,MinHeight=80};
      AutomationProperties.SetName(preview,plan.CanRevise?"KI-Entwurf bearbeiten":"Paralleler Entwurf");
      surface.Children.Add(new Border {Background=Brushes.White,Child=preview,Padding=new(14,11,13,12),CornerRadius=new(13)});
      if(plan.CanRevise)
      {
        var counter=Label("",12,secondary);
        counter.Margin=new(3,5,0,0);
        void Length()
        {
          int n=preview.Text.ReplaceLineEndings("\n").Length;
          counter.Text=n+" Zeichen · "+(n>1100?"Über 1.100 Zeichen. Hier kürzen.":"Hier direkt bearbeiten");
          counter.Foreground=n>1100?Ink("#904409"):secondary;
        }
        preview.TextChanged+=(_,_)=>{plan.Revise(preview.Text);Length();};
        Length();
        surface.Children.Add(counter);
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
    updateParallel=()=>
    {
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
    own.TextChanged+=(_,_)=>plan.Note=own.Text;
    block.Children.Add(own);
    block.Children.Add(Label("Bleibt lokal und ergänzt die gespeicherte Datei.",12,secondary));
    surface.Children.Add(new Border {Child=block,Padding=new(14,10,14,10),Background=Brushes.White,CornerRadius=new(14)});
    var bottom=new DockPanel {Margin=new(0,13,0,0)};
    var clear=Btn("Löschen",()=>ParallelCommand?.Invoke("forget"),false,"Parallele Arbeit löschen");
    var back=Btn("Im Hintergrund",()=>ParallelCommand?.Invoke("back"));
    foreach(var b in new[]{clear,back}) { b.Margin=new(0,0,6,0); bottom.Children.Add(b); }
    bottom.Children.Add(Btn(itemNow.Extension==".pptx"?"PowerPoint speichern":"Word speichern",()=>ParallelCommand?.Invoke("save"),true));
    root.Children.Add(bottom);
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
