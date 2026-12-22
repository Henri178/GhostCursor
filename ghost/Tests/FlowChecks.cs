using GhostCursor;
using System.IO;

internal static class FlowChecks
{
  internal static void Run(Action<bool,string> check)
  {
    long clock=0;
    var now = new DateTime(2026,1,7,9,0,0);
    var web=new Surface(11,11,11,Tool.Browser);
    var word=new Surface(12,12,12,Tool.Word);
    var ppt=new Surface(13,13,13,Tool.Slides);
    var notes=new Surface(14,14,14,Tool.Notes);
    var mail=new Surface(15,15,15,Tool.Mail);
    var code=new Surface(16,16,16,Tool.Code);
    var files=new Surface(17,17,17,Tool.Files);
    const string text="Bitte prüfe die Quartalszahlen. Umsatz steigt um 12 Prozent. Der Workshop ist morgen um 10:30 Uhr für 45 Minuten.";
    var data=new Sample(web,text);
    var profile=new Preferences();
    var flow=new Flow(profile,null,()=>clock,()=>now);
    void Read(Sample input) {
      flow.Observe(input.Source,input);clock+=500;flow.Observe(input.Source,input);
    }
    Read(data);
    check(flow.Ready && flow.Current==null,"Bereitet mehrere Varianten vor dem Wechsel vor");
    flow.Observe(word,null);
    var plan=flow.Current!;
    check(plan.Options.Any(x=>x.Kind==TaskKind.Brief && x.Body.Contains("12 Prozent")),"Browser nach Word");
    check(plan.Options.Any(x=>x.Kind==TaskKind.Tasks && x.Body.Contains("Quartalszahlen")),"Aufgaben extrahiert");
    flow.Observe(ppt,null);
    check(flow.Current?.RouteText=="Browser  →  Word  →  PowerPoint" && flow.Current.Options[0].Kind==TaskKind.Slides,"Drei Apps ohne erneute Auswahl");
    check(!flow.Valid(plan,plan.Options[0]),"Veralteter Entwurf gesperrt");
    var original=flow.Current!;
    flow.Finish(original,original.Options[0],false);
    flow.Observe(ppt,null);
    check(flow.Current==null,"Ablehnung bleibt wirksam");
    flow.Clear();
    Read(data);
    flow.Observe(mail,null);
    var slot=flow.Current!.Options.First().Meeting!;
    check(slot.Start==now.Date.AddDays(1).AddHours(10.5) && slot.Minutes==45 && slot.Busy==null,"Termin ohne Kalenderzugriff");
    check(slot.Compare([(slot.Start.AddMinutes(-20),slot.Start)]).Busy==false,"Direkter Anschluss ist frei");
    var busy=slot.Compare([(slot.Start,slot.End)]);
    check(busy.Busy==true && busy.Alternative==slot.End,"Alternative nach Konflikt");
    check(slot.Ics().Contains("STATUS:TENTATIVE\r\n") && !slot.Ics().Contains("ATTENDEE"),"Entwurf ohne Teilnehmer");
    check(Slot.Parse("Termin morgen um 10 oder 11 Uhr und 12 Uhr",now)==null && Slot.Parse("Termin am 31.02.2028 um 14 Uhr",now)==null,"Unklare oder ungültige Daten ablehnen");
    check(Slot.Parse("Treffen am 09.01.2026 um 11 Uhr",now)?.Start==now.Date.AddDays(2).AddHours(11),"Explizites Datum");
    flow.Clear(); Read(new(web,"Der Umzug steht bevor. Bitte prüfe die Testdaten für den Umzug."));
    flow.Observe(notes,null);
    check(flow.Current?.Options[0].Kind==TaskKind.Tasks,"Expliziter Arbeitsauftrag vor allgemeiner Notiz");
    flow.Clear(); Read(new(mail,text));clock+=480;flow.Observe(mail,new(mail,text));
    check(flow.Current!.Options.Any(d=>d.Kind==TaskKind.Reply && d.Body.Contains("Quartalszahlen")),"Antwort aus Mailanfrage");
    flow.Clear(); Read(new(web,"ModuleNotFoundError: No module named sample"));flow.Observe(code,null);
    check(flow.Current?.Options[0].Kind==TaskKind.Fix,"Browser nach VS Code mit Diagnose");
    flow.Clear();
    var error = new Sample(code, "ModuleNotFoundError: No module named sample");
    Read(error);
    clock+=500; flow.Observe(code,error);
    var diagnosis = flow.Current!;
    check(diagnosis.Options[0] is { Kind: TaskKind.Fix } fix && fix.Body.Contains("Python-Interpreter"),
      "VS Code priorisiert die passende Diagnose im aktiven Editor");
    flow.Observe(code,null);
    check(!flow.HasInput && !flow.Valid(diagnosis,diagnosis.Options[0]),
      "Aufgehobene Markierung entfernt die Diagnose");
    Read(new(code,"const total = prices.reduce(sum)"));
    clock+=500; flow.Observe(code,new(code,"const total = prices.reduce(sum)"));
    check(flow.Current!.Options.All(d => d.Kind != TaskKind.Fix) && flow.Current.Options[0].Kind == TaskKind.Tasks,
      "Neue Funktion erhält Testideen ohne alte Fehlerdiagnose");
    flow.Clear(); Read(new(word,"Das ist  ein ein Test ."));flow.Observe(notes,null);
    check(flow.Current!.Options.Any(o=>o.Body=="Das ist ein Test."),"Textkorrektur");
    flow.Clear(); Read(new(files,"",[@"C:\Foto.png",@"C:\Plan.pdf",@"C:\Zwei.jpg"]));
    clock+=500;flow.Observe(files,new(files,"",[@"C:\Foto.png",@"C:\Plan.pdf",@"C:\Zwei.jpg"]));
    check(flow.Current!.Options[0].Body.Contains("Bilder  ·  2"),"Gruppierung nach Dateityp");
    flow.Observe(new(8,8,8,Tool.Blender),null);
    check(flow.Current!.Options[0].Manifest==@"C:\Foto.png"+"\n"+@"C:\Zwei.jpg","Blender-Importliste nur mit Bildern");
    flow.Observe(new(7,7,7,Tool.Photoshop),null);
    check(flow.Current!.Options[0].Kind==TaskKind.Layers,"Photoshop-Ebenen");
    var before = flow.Current!;
    var revised = new Sample(files, "", [@"C:\Projekt\Anderes.png", @"C:\Projekt\Auswahl.txt"]);
    flow.Observe(files,revised);
    check(!flow.Valid(before,before.Options[0]) && !flow.Ready,
      "Neue Explorer-Auswahl sperrt den bisherigen Import sofort");
    clock+=950; flow.Observe(files,revised);
    var groups = flow.Current!;
    check(groups.Options[0].Kind == TaskKind.Organize && groups.Options[0].Body.Contains("Dokumente")
      && groups.Options[0].Body.Contains("Bilder") && groups.Options.All(d => !Panel.Assisted(groups,d)),
      "Gemischte Auswahl bleibt lokal und wird nach Dateityp gruppiert");
    foreach (var target in new[]{ Tool.Blender, Tool.Photoshop })
    {
      flow.Observe(new(19,19,19,target),null);
      check(flow.Current!.Options[0].Manifest == revised.Paths![0],
        $"{target} erhält ausschließlich das neu ausgewählte Bild");
    }
    check(!Drafts.LocalAsset(@"\\server\bild.png")&&!Drafts.LocalAsset(@"C:\bild.jsx"),"Keine Netzwerkpfade oder Skripte");
    flow.Observe(null,null);
    check(!flow.Ready,"Unbekannte App entfernt Entwürfe");
    flow.Answer(text);flow.Observe(ppt,null);
    check(flow.Current?.Route[0]==Tool.Opensky && flow.Current.Options[0].Body.Contains("12 Prozent"),"Vorhandene Opensky-Antwort direkt zur Folie");
    clock+=45001;flow.Observe(ppt,null);
    check(flow.Current==null,"Antwort erlischt");
    check(Drafts.Build(new(web,"password: geheim"),now,null).Length==0,"Erkennbare sensible Auswahl ignoriert");
    string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".json");
    try {
      var pref=new Preferences(path);
      for(int i=0;i<5;i++)pref.Learn([Tool.Browser,Tool.Word,Tool.Mail],TaskKind.Reply,true);
      var other=new Preferences(path);
      var seq=new Flow(other,null,()=>clock,()=>now);
      seq.Observe(web,data);clock+=600;seq.Observe(web,data);
      check(seq.Prediction?.Contains("Outlook")==true,"Erlerntes Ziel nach Neustart");
      seq.Observe(word,null);seq.Observe(mail,null);
      check(seq.Current!.Options[0].Kind==TaskKind.Reply,"Reihenfolge durch bestätigte Auswahl verändert");
      check(!File.ReadAllText(path).Contains("Quartal") && !File.ReadAllText(path).Contains("Workshop"),"Keine Inhalte im Lernprofil");
      File.WriteAllText(path,"{");
      check(new Preferences(path).StorageError,"Defektes Profil ignoriert");
    } finally {File.Delete(path);}
  }
}
