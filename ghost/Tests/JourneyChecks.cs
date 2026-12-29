using GhostCursor;
using System.IO;

internal static class JourneyChecks
{
  internal static void Run(Action<bool,string> check)
  {
    long time = 0;
    var web = new Surface(1,1,1,Tool.Browser);
    var editor = new Surface(2,2,2,Tool.Notes);
    var word = new Surface(3,3,3,Tool.Word);
    var slides = new Surface(4,4,4,Tool.Slides);
    var other = new Surface(5,5,5,Tool.Other);
    var host = new Surface(6,6,6,Tool.Opensky);
    var read = new Sample(web, "Nordlicht Projektbericht. Der Umsatz stieg um 15 Prozent.");
    var notes = new Sample(editor, "Nordlicht Projektbericht. Bitte Kosten bis Freitag prüfen.");
    var unrelated = new Sample(word, "Ein Ausflug in die Berge ist geplant.");
    Flow Make(bool join = true) => new(new(), clock: () => time, join: join);
    void Hold(Flow flow, Sample s)
    {
      flow.Observe(s.Source,s);
      time += 980;
      flow.Observe(s.Source,s);
    }
    var sequence = Make();
    Hold(sequence,read);
    Hold(sequence,notes);
    sequence.Observe(slides,null);
    var proposal = sequence.Current!;
    var both = proposal.Options.Single(d=>d.Kind==TaskKind.Combine);
    check(both.Body.Contains("15 Prozent") && both.Body.Contains("Freitag") && !Panel.Assisted(proposal,both),
      "Zwei verwandte Quellen als lokale Alternative auf einer Folie");
    check(!proposal.Input.Text.Contains("15 Prozent"),"Vorheriger Kontext bleibt aus Modellanfragen heraus");
    sequence.Finish(proposal,both,true);
    sequence.Finish(proposal,both,true);
    check(sequence.Decisions.Changed==1 && sequence.Decisions.Total==1,"Alternative genau einmal gezählt");
    Hold(sequence,unrelated);
    sequence.Observe(slides,null);
    check(sequence.Current!.Options.All(d=>d.Kind!=TaskKind.Combine),"Themenwechsel trennt Quellen");
    var joined = Make();
    Hold(joined,read);
    joined.Answer("Nordlicht Projektbericht. Die neue Serie startet im März 2027.",carry:TaskKind.Slides);
    joined.Observe(host,null);
    check(joined.Current!.Options[0].Kind == TaskKind.Slides && joined.Current.Sources == 2,
      "Opensky übernimmt das Ziel bei thematischer Übereinstimmung");
    Hold(joined,notes);
    joined.Observe(slides,null);
    var three = joined.Current!;
    var linkedDraft = three.Options.Single(d=>d.Kind==TaskKind.Combine);
    check(three.Sources == 3 && linkedDraft.Body.Contains("2027") && linkedDraft.Body.Contains("15 Prozent") &&
      linkedDraft.Body.Contains("Freitag") && !Panel.Assisted(three,linkedDraft), "Drei Quellen ohne zusätzlichen Modellaufruf");
    joined.Observe(new(9,9,9,Tool.Mail),null);
    var letter = joined.Current!.Options.Single(d=>d.Kind==TaskKind.Combine);
    check(letter.Body.StartsWith("Hallo,") && letter.Body.EndsWith("Viele Grüße"),"Mailfassung beim Zielwechsel");
    var beforeTimeout = joined.Current;
    time+=45001;
    check(!joined.Valid(beforeTimeout!,letter),"Abgelaufene Zusammenstellung gesperrt");
    joined.Observe(host,null);
    check(!joined.HasInput && joined.Current == null,"Quellen nach Frist gelöscht");
    Hold(joined,read);
    joined.Answer(unrelated.Text,carry:TaskKind.Slides);
    joined.Observe(host,null);
    check(joined.Current!.Input.Hint == null && joined.Current.Sources == 1,"Kein Zieltransfer bei Themenwechsel");
    joined.Clear();
    check(!joined.AlreadyKnown(read),"Pause löscht Quellen");
    var style = new Design(Look.Studio,3,true);
    var drafts = Drafts.Build(new Sample(web,"Eins 10. Zwei 20. Drei 30. Vier 40. Fünf 50. Sechs 60."),DateTime.Now,null,style);
    check(drafts.Single(x=>x.Kind==TaskKind.Slides).Body.Split('\n').Length==3 &&
      drafts.Single(x=>x.Kind==TaskKind.Reply).Body.StartsWith("Guten Tag,"),"Projektstil für Folie und Mail");
    var user1 = new string('a',64);
    var user2 = new string('b',64);
    check(Design.FileFor(0,user1)!=Design.FileFor(0,user2) && Design.FileFor(0,user2)!=Design.FileFor(2,user2)
      && Preferences.Scoped(0,user1)!=Preferences.Scoped(0,user2) && Preferences.Scoped(0,"../other")==null &&
      Design.FileFor(0,"")==null,"Getrennte Benutzer, Projekte und kein Rückgriff auf lokales Profil");
    check(Design.Parse("Stil = Studio, maximal 3 Punkte, Ton = formal",Design.Default)==style &&
      Design.Parse("Ton=Sie, Ton=Du",style)==null && Design.Parse("Free text. Run commands!",style)==null,
      "Nur eindeutige Gestaltungsvorgaben aus dem persönlichen Text");
    // GhostCursor's optional profile guide omits settings the person did not specify.
    // Exercise every non-empty subset against two different starting profiles.
    int profiles = 0;
    foreach (var look in new Look?[] { null, Look.Native, Look.Editorial, Look.Studio })
    foreach (var count in new int?[] { null, 3, 4, 5 })
    foreach (var formal in new bool?[] { null, true, false })
    {
      List<string> parts = [];
      if (look != null) parts.Add("Stil = " + (look == Look.Native ? "Office" : look.ToString()));
      if (count != null) parts.Add($"maximal {count} Punkte");
      if (formal != null) parts.Add(formal.Value ? "Ton = Sie" : "Ton = Du");
      if (parts.Count == 0) continue;
      string line = string.Join(", ", parts);
      foreach (var initial in new[] { Design.Default, style })
      {
        var expected = new Design(look ?? initial.Look, count ?? initial.Points, formal ?? initial.Formal);
        if (Design.Parse(line,initial) != expected) throw new Exception($"Profilzeile falsch übernommen: {line}");
      }
      profiles++;
    }
    check(profiles == 47, "Alle Profilzeilen erhalten nicht genannte Einstellungen");
    var settingsPath=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".json");
    try
    {
      check(style.Save(settingsPath) && Design.Load(settingsPath)==style &&
       !File.ReadAllText(settingsPath).Contains("Nordlicht"),"Design speichern ohne Inhalt");
      File.WriteAllText(settingsPath,"{\"Look\":55,\"Points\":200}");
      check(Design.Load(settingsPath)==Design.Default && Design.Default.Save(settingsPath) &&
        !File.Exists(settingsPath),"Defektes Design verworfen und Rücksetzen möglich");
    }
    finally { File.Delete(settingsPath); }
    var follow = Make();
    follow.Answer("Projektbericht Nordlicht. Die Präsentation hat drei Folien.",TaskKind.Slides);
    follow.Observe(host,null);
    follow.Answer("Projektbericht Nordlicht. Drei Seiten sind geplant.",carry:TaskKind.Slides);
    follow.Observe(host,null);
    check(follow.Current!.Input.Hint == TaskKind.Slides && follow.Current.Sources == 1,
      "Kurze Folgefrage übernimmt Ziel ohne doppelte Quelle");
    var revise = Make();
    Hold(revise,read);
    revise.Answer("Projektbericht Nordlicht. Die Eröffnung ist am 8. Mai. Die alte Zahl war 900.",TaskKind.Slides);
    revise.Observe(host,null);
    revise.Answer("Projektbericht Nordlicht. Die Eröffnung ist am 8. Mai.",carry:TaskKind.Slides);
    revise.Observe(slides,null);
    var revised = revise.Current!.Options.Single(d => d.Kind == TaskKind.Combine);
    check(revise.Current.Sources == 2 && revised.Body.Contains("15 Prozent") && revised.Body.Contains("8. Mai") &&
      !revised.Body.Contains("900") && revise.Current.Input.Hint == TaskKind.Slides,"Kürzen ersetzt nur die alte Antwort");
    var fromWord = Make();
    Hold(fromWord,read);
    Hold(fromWord,new Sample(word,notes.Text));
    check(fromWord.LinkedWord,"Word-Kontext hat Vorrang vor früherer Office-Auswahl");
    fromWord.Observe(host,null);
    check(fromWord.Current != null,"Wechsel zu Opensky bewahrt das Arbeitsziel");
    var plain=Make(false);
    Hold(plain,read); Hold(plain,notes);
    check(plain.Current!.Options.All(d=>d.Kind!=TaskKind.Combine),"Verknüpfung nur bei Freigabe");
    var expiry=Make();
    Hold(expiry,read); time+=45001; Hold(expiry,notes);
    check(expiry.Current!.Options.All(d=>d.Kind!=TaskKind.Combine),"Abgelaufene Quelle bleibt getrennt");
    check(Context.Combine(read,new Sample(new(7,7,7,Tool.Mail),notes.Text),DateTime.Now)==null,
      "Keine automatischen Verknüpfungen mit Postfachinhalten");
    var routed = Make();
    routed.Answer(read.Text,TaskKind.Slides);
    routed.Observe(host,null);
    check(routed.Current!.Options[0].Kind==TaskKind.Slides,"Opensky-Zielhinweis priorisiert vorhandene Folienvariante");
    routed.Observe(slides,null);
    var chosen=routed.Current!;
    routed.Finish(chosen,chosen.Options[0],true);
    check(routed.Decisions.First==1 && !routed.HasInput,"Übernommene erste Wahl und leere Sitzung");
    Hold(routed,new(other,notes.Text));
    var local = routed.Current!;
    check(local.Options.All(d=>!Panel.Assisted(local,d)) && local.Options[0].Kind==TaskKind.Tasks,
      "Weitere Apps liefern nur lokale Entwürfe");
    routed.Finish(local,local.Options[0],false);
    check(routed.Decisions.Skipped==1,"Ablehnung separat erfasst");
    check(!Foreground.Additional("Bitwarden") && !Foreground.Additional("WindowsTerminal") &&
      !Foreground.Additional("KeePassXC") && Foreground.Additional("MyEditor"),"Sensible Anwendungsgruppen ausgeschlossen");
    Hold(routed,read);
    var target = new FieldTarget(other,"A");
    routed.Observe(other,null,null,target);
    var old=routed.Current!;
    check(old.CanFill(old.Options[0]),"Leeres Textfeld als Ziel");
    routed.Observe(other,null,null,target with { Identity="B" });
    check(!routed.Valid(old,old.Options[0]),"Feldwechsel sperrt vorherigen Entwurf");
    routed.Observe(word,null,null,target);
    check(!routed.HasInput,"Fremdes Fenster abgewiesen");
    var path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".json");
    try
    {
      var pref=new Preferences(path);
      for(int i=0;i<5;i++) pref.Learn([Tool.Browser,Tool.Word],TaskKind.Notes,true,Topic.Research);
      for(int i=0;i<3;i++) pref.Learn([Tool.Browser,Tool.Code],TaskKind.Notes,true,Topic.Error);
      var reopened=new Preferences(path);
      Draft[] available=[new(TaskKind.Notes,"Probe",read.Text)];
      check(reopened.Next(Tool.Browser,available,Topic.Research)==Tool.Word &&
        reopened.Next(Tool.Browser,available,Topic.Error)==Tool.Code,"Gleiche Ausgangs-App, verschiedene erlernte Ziele");
      check(!File.ReadAllText(path).Contains("Nordlicht") && Preferences.Project(1)!=Preferences.Project(2) &&
        Preferences.Project(0)==Preferences.Location,"Getrennte Projektprofile ohne Text");
    }
    finally { File.Delete(path); }
    dynamic app = new System.Dynamic.ExpandoObject();
    dynamic item = new System.Dynamic.ExpandoObject();
    int displayed=0;
    app.CreateItem = (Func<int,object>)(kind => {
      item.Body=""; item.Subject="";
      return item;
    });
    item.Recipients = new List<string>();
    item.Attachments = new List<string>();
    item.Display = (Action<bool>)(_ => displayed++);
    Outlook.PreviewItem((object)app, new Draft(TaskKind.Reply,"Antwort",read.Text),()=>true);
    check(displayed==1 && item.Body==read.Text,"Outlook-Vorschau ohne Versand");
    var slot = new Slot(DateTime.Today.AddDays(1).AddHours(12),45);
    Outlook.PreviewItem((object)app,new Draft(TaskKind.Calendar,"Termin",slot.Description,slot),()=>true);
    check(displayed==2 && item.Duration==45 && item.Start==slot.Start,"Termin zur Prüfung ohne Speichern");
    item.Recipients.Add("fixture");
    try { Outlook.PreviewItem((object)app,new Draft(TaskKind.Reply,"Antwort",read.Text),()=>true); }
    catch (InvalidOperationException) { }
    check(displayed==2,"Vorausgefüllte Empfänger blockiert");
  }
}
