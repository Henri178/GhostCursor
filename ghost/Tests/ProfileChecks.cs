using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using GhostCursor;

internal static class ProfileChecks
{
  internal static void Run(Action<bool,string> check,bool preview)
  {
    var dir=Directory.CreateTempSubdirectory("GhostCursor-Profil-");
    string path=Path.Combine(dir.FullName,"choices.json"), design=path+".design";
    const string other="Inhalt einer anderen Datei";
    var failures=new List<string>();
    void Verify(bool ok,string name)
    {
      if(!ok)failures.Add(name);
      else check(true,name);
    }
    void Learn(Preferences p)=>p.Learn([Tool.Word,Tool.ParallelOutput],TaskKind.Brief,true);
    bool Preserved(string name)=>File.Exists(name) && File.ReadAllText(name)==other;
    try
    {
      File.WriteAllText(path+".tmp",other);
      File.WriteAllText(design+".tmp",other);
      var first=new Preferences(path);
      var second=new Preferences(path);
      Learn(first);
      var initial=File.ReadAllBytes(path);
      Verify(!first.StorageError && Preserved(path+".tmp"),"Fremde temporäre Datei neben Lernprofil bleibt erhalten");
      var chosen=new Design(Look.Studio,3,true);
      Verify(chosen.Save(design) && Design.Load(design)==chosen && Preserved(design+".tmp"),
        "Gestaltung benutzt eine eigene temporäre Datei");
      Learn(second);
      Verify(second.StorageError && initial.SequenceEqual(File.ReadAllBytes(path)),
        "Ältere Sitzung ersetzt kein neu angelegtes Profil");
      var reopened=new Preferences(path);
      var stale=new Preferences(path);
      Learn(reopened);
      var current=File.ReadAllBytes(path);
      stale.Learn([Tool.Browser,Tool.Word],TaskKind.Reply,false);
      Verify(stale.StorageError && current.SequenceEqual(File.ReadAllBytes(path)),
        "Ältere Sitzung ersetzt keine neueren Entscheidungen");
      File.Delete(path);
      Learn(reopened);
      Verify(reopened.StorageError && !File.Exists(path),"Gelöschtes Lernprofil bleibt bei alter Sitzung gelöscht");
      foreach(string bad in new[]{"null","[{}]","[null]","["+new string(' ',262144)+"]"})
      {
        File.WriteAllText(path,bad);
        var broken=new Preferences(path);
        Learn(broken);
        Verify(broken.StorageError && File.ReadAllText(path)==bad,"Ungültiges Profil bleibt unverändert ("+bad.Length+")");
      }
      Verify(Preferences.Scoped(-1,null)==null && Preferences.Scoped(3,new string('a',64))==null,
        "Unbekanntes Projekt hat keinen Zugriff auf Standard");
      File.Delete(path);
      var test=new Preferences(path);
      Learn(test);
      var staleReview=new Preferences(path);
      Learn(test);
      Verify(!staleReview.Reset() && File.Exists(path),"Löschung über eine veraltete Profilansicht gesperrt");
      Verify(test.Reset() && !File.Exists(path) && Preserved(path+".tmp") && !test.Enabled &&
        test.PreferredOutput(Tool.Word)==null,"Löschen entfernt nur das gewählte Lernprofil und beendet das Lernen");
      var currentStyle=Design.Load(design,out var oldStyle);
      var changed=new Design(Look.Editorial,4);
      Verify(currentStyle==chosen && changed.Save(design) && !Design.Default.SaveTo(oldStyle) &&
        Design.Load(design)==changed,"Veraltete Gestaltungsansicht kann neuere Wahl nicht zurücksetzen");
      var trial=new Preferences(path);
      trial.Learn([Tool.Browser,Tool.Word,Tool.Mail],TaskKind.Reply,true,Topic.Research);
      trial.Learn([Tool.Browser,Tool.Word,Tool.Mail],TaskKind.Reply,false,Topic.Research);
      var card=new Card(()=>{},()=>{},(_,_)=>{},(slot,key)=>key==""?null:slot==1?path:null);
      try
      {
        card.SetAccount("");
        card.Page(5);
        Verify(!Control<CheckBox>("Aus Entscheidungen lernen").IsEnabled,
          "Ohne bestätigtes ChatGPT-Profil bleibt Lernen gesperrt");
        card.SetAccount(new string('f',64));
        card.Page(5);
        Click("Projekt 1");
        Control<CheckBox>("Aus Entscheidungen lernen").IsChecked=true;
        Verify(card.SaveChoices && card.Project==1 && card.StyleChoice==changed,"Freigabe für gewähltes Projekt");
        Click("Projekt 2");
        Verify(!card.SaveChoices && card.Project==2 && card.StyleChoice==Design.Default,
          "Projektwechsel beendet die vorige Lernfreigabe");
        Click("Projekt 1");
        Click("Lernprofil ansehen");
        Verify(Children(card.Body).OfType<TextBlock>().Any(x=>x.Text=="Mail · 1 angenommen · 1 abgelehnt") &&
          !card.SaveChoices,"Profilansicht zählt Quelle, Zwischenziel und Thema nur einmal und aktiviert kein Lernen");
        if(preview)card.Export("../work/ghost-choices.png");
        Click("Lernprofil löschen");
        var oldConfirm=Control<Button>("Jetzt löschen");
        Click("Abbrechen");
        oldConfirm.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Verify(File.Exists(path),"Abgebrochene Löschung kann nicht nachträglich ausgelöst werden");
        Click("Lernprofil löschen");
        oldConfirm=Control<Button>("Jetzt löschen");
        Click("Projekt 2");
        Click("Projekt 1");
        oldConfirm.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Verify(File.Exists(path),"Projektwechsel verwirft auch die alte Bestätigung bei Rückkehr");
        Click("Lernprofil ansehen");
        Click("Lernprofil löschen");
        Learn(trial);
        Click("Jetzt löschen");
        Verify(File.Exists(path),"Nur der geprüfte Profilstand darf gelöscht werden");
        Control<CheckBox>("Aus Entscheidungen lernen").IsChecked=true;
        Click("Lernprofil ansehen");
        Click("Lernprofil löschen");
        Click("Jetzt löschen");
        Verify(!File.Exists(path) && !card.SaveChoices && !Control<CheckBox>("Aus Entscheidungen lernen").IsChecked!.Value &&
          Design.Load(design)==changed && Preserved(path+".tmp"),"Bestätigte Löschung lässt Gestaltung und Nachbardatei unverändert");
        card.SaveChoices=card.ShareStyle=card.Join=true;
        card.SetAccount("ungültig");
        Verify(card.Account=="" && card.Project==0 && !card.SaveChoices && !card.ShareStyle && !card.Join &&
          card.LearningPath==null,"Ungültiges Konto verwirft Projekt, Zugriffe und Freigaben");
        T Control<T>(string name) where T:FrameworkElement=>Children(card.Body).OfType<T>()
          .Single(x=>AutomationProperties.GetName(x)==name);
        void Click(string name)=>Control<Button>(name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
      }
      finally {card.Close();}
    }
    finally
    {
      foreach(string file in new[]{path,design,path+".tmp",design+".tmp"})File.Delete(file);
      dir.Delete();
    }
    if(failures.Count>0)throw new Exception(string.Join(" / ",failures));
  }

  private static IEnumerable<DependencyObject> Children(DependencyObject parent)
  {
    foreach(var child in LogicalTreeHelper.GetChildren(parent).OfType<DependencyObject>())
    {
      yield return child;
      foreach(var nested in Children(child))yield return nested;
    }
  }
}
