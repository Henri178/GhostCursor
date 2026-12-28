using System.Windows;
using System.Windows.Controls;

namespace GhostCursor;

internal sealed partial class Card
{
  private StackPanel? profileView;

  private void ProfileReview(StackPanel panel,CheckBox? learning=null)
  {
    if(LearningPath is not string path)return;
    var box=new StackPanel { Margin=new(0,5,0,6) };
    profileView=box;
    string name=Project==0?"Standard":"Projekt "+Project;
    bool Current()=>profileView==box && path==LearningPath;
    void CloseReview(string? message=null)
    {
      box.Children.Clear();
      box.Children.Add(Btn("Lernprofil ansehen",Show));
      if(message!=null)box.Children.Add(Label(message,13,ice));
    }

    void Show()
    {
      if(!Current())return;
      var data=new Preferences(path);
      var entries=data.Summary().Select(x=>$"{ShortName(x.Kind)} · {x.Yes} angenommen · {x.No} abgelehnt").ToArray();
      var heading=Section("Lernprofil · "+name);
      box.Children.Clear();
      box.Children.Add(heading);
      if(data.StorageError)box.Children.Add(Label("Profil konnte nicht gelesen werden.",13,secondary));
      else if(entries.Length==0)box.Children.Add(Label("Noch keine Entscheidungen gespeichert.",13,secondary));
      else
      {
        box.Children.Add(Label(string.Join("\n",entries),13));
        box.Children.Add(Label("Ältere Entscheidungen zählen weniger. Texte und Dateinamen werden nicht gespeichert.",12,secondary));
      }
      var actions=new StackPanel {Margin=new(0,6,0,0)};
      box.Children.Add(actions);
      actions.Children.Add(Btn("Profil ausblenden",()=>CloseReview()));
      if(data.HasFile)
      {
        var remove=Btn("Lernprofil löschen",()=>
        {
          if(!Current())return;
          actions.Children.Clear();
          actions.Children.Add(Label("Lernprofil für „"+name+"“ löschen und Lernen ausschalten? Die Gestaltung bleibt erhalten.",13));
          var cancel=Btn("Abbrechen",Show);
          actions.Children.Add(cancel);
          var confirm=Btn("Jetzt löschen",()=>{});
          confirm.Click+=(_,_)=>{
            if(!Current() || !actions.Children.Contains(confirm) || !box.Children.Contains(actions))return;
            if(!data.Reset())
            {
              CloseReview("Löschen gesperrt. Bitte den aktuellen Stand erneut ansehen.");
              return;
            }
            SaveChoices=false;
            if(learning!=null)learning.IsChecked=false;
            LastSession=null;
            CloseReview("Lernprofil gelöscht · "+name);
          };
          confirm.Margin=new(0,5,0,0);
          actions.Children.Add(confirm);
          Dispatcher.InvokeAsync(()=>{if(Current())actions.BringIntoView();});
        });
        remove.Margin=new(0,5,0,0);
        actions.Children.Add(remove);
      }
      Dispatcher.InvokeAsync(()=>{if(Current())heading.BringIntoView();});
    }
    CloseReview();
    panel.Children.Add(box);
  }
}
