using GhostCursor;
using System.IO;
using System.Text;

internal static class TargetChecks
{
  private sealed record Reservation(WorkItem Draft,ParallelPlan Plan,long Version,Tool App,long Left=60000)
    : PendingTarget(Draft,Plan,Version)
  {
    internal override Tool? Destination=>App;
    internal override long Remaining=>Left;
    internal override string Label=>Flow.Name(App);
  }

  internal static void Run(Action<bool,string> check)
  {
    var halls=new ExcelBounds(3,2,4,3);
    foreach(var blocked in new ExcelBounds[]{new(3,2,4,3),new(2,1,1,1),new(7,5,1,1),new(7,2,4,3),
      new(3,5,4,3),new(1,1,16,16),new(4,3,1,1)})
      check(!halls.SeparatedFrom(blocked) && !blocked.SeparatedFrom(halls),
        "Excel-Liste einschließlich Rand gesperrt bei "+blocked);
    foreach(var free in new ExcelBounds[]{new(1,1,1,4),new(8,2,4,3),new(3,6,4,3),new(1048576,16384,1,1)})
      check(halls.SeparatedFrom(free) && free.SeparatedFrom(halls),
        "Excel-Abstand in beiden Richtungen geprüft bei "+free);
    var dir=Directory.CreateTempSubdirectory("GhostCursor-Test-");
    var file=Path.Combine(dir.FullName,"Beitrag.txt");
    const string body="Änderungen für die nächste Runde";
    void Reject(Action action,string label)
    {
      try { action(); }
      catch(Exception error) when(error is InvalidOperationException or ArgumentException or IOException)
      { check(true,label);return; }
      throw new Exception(label);
    }
    try
    {
      var source=new Selection(["001","Süd"],["2025"],new double[,]{{-12.5},{34}},false,false,"A1:B3");
      var table=ExcelTable.Prepare(source);
      var cells=table.Cells();
      source.Values[1,0]=99;
      cells[0,0]="Änderung";
      check(table.Body=="Kategorie\t2025\n001\t-12,5\nSüd\t34" &&
        (string)table.Cells()[0,0]=="'Kategorie" && (string)table.Cells()[1,0]=="'001" &&
        (double)table.Cells()[2,1]==34 && table.Matches(new object[,]{{"Kategorie","2025"},{"001",-12.5},{"Süd",34d}}),
        "Unabhängige Tabellenvorschau mit wörtlichen Beschriftungen und echten Zahlen");
      check(!table.Matches(new object[,]{{"Kategorie","2025"},{"001","-12,5"},{"Süd",34d}}) &&
        !table.Matches(new object[,]{{"Kategorie","2025"},{"001",-12.5},{"Süd",99d}}),
        "Tabellenprüfung erkennt Text statt Zahl und geänderte Innenwerte");
      foreach(string bad in new[]{" =A1","@SUM(A1)","+1","-2","'Text","Neu\nZeile","\u200b=1","B\tC"})
        Reject(()=>ExcelTable.Prepare(source with { Labels=["Nord",bad] }),"Unsichere Tabellenbeschriftung verworfen");
      Reject(()=>ExcelTable.Prepare(source with { Keys=["A","B"] }),"Fehlende Tabellenspalte");
      Reject(()=>ExcelTable.Prepare(source with { Values=new double[,]{{1},{double.NaN}} }),"Ungültige Zahl in der Tabelle");
      var rate=ExcelTable.Prepare(source with { Percent=true,Values=new double[,]{{.174},{.21}} });
      check(rate.Body.Contains("17,4 %") && rate.NumberFormat("0.0%") && !rate.NumberFormat("0%") &&
        rate.NumberFormat("0,0%",",") && !rate.NumberFormat("0.0%",",") && !rate.NumberFormat("#.#00%",",") &&
        !rate.NumberFormat("General") && !table.NumberFormat("0.0%") && !table.NumberFormat("@") &&
        (double)rate.Cells()[1,1]==.174,"Prozentanzeige und gespeicherter Bruch stimmen überein");
      var target=new EditorFile(file);
      var expired=new TextReview(target,body,Environment.TickCount64);
      check(!expired.Claim(),"Abgelaufene Textfreigabe");
      var ready=new TextReview(target,body,Environment.TickCount64+10000);
      Reject(()=>ready.Commit(()=>true),"Schreiben ohne Freigabe gesperrt");
      check(ready.Claim() && !ready.Claim(),"Genau eine Freigabe pro Text");
      Reject(()=>ready.Commit(()=>false),"Abbruch vor dem Dateizugriff");
      Reject(()=>ready.Commit(()=>true),"Verbrauchte Freigabe bleibt ungültig");
      Reject(()=>new EditorFile(file+".cmd"),"Nur Textdateien");
      check(ForegroundPartner.Supported(Tool.Browser,"Chrome_WidgetWin_1") &&
        ForegroundPartner.Supported(Tool.Browser,"MozillaWindowClass") &&
        ForegroundPartner.Supported(Tool.Notes,"Notepad") &&
        ForegroundPartner.Supported(Tool.Code,"Chrome_WidgetWin_1"),
        "Bekannte Hauptfenster von Browser und Texteditor zugeordnet");
      check(ForegroundPartner.Capture(0)==null && !ForegroundPartner.Supported(Tool.Other,"Chrome_WidgetWin_1") &&
        !ForegroundPartner.Supported(Tool.Mail,"Chrome_WidgetWin_1") &&
        !ForegroundPartner.Supported(Tool.Browser,"#32770") &&
        !ForegroundPartner.Supported(Tool.Word,"XLMAIN"),"Fremde Fenster, falsche Klassen und Dialoge abgewiesen");
      var browser=new ForegroundPartner(new(0,0,0,Tool.Browser),"Chrome_WidgetWin_1",null);
      var doc=new OfficeWindow(1,1,1,"WINWORD","");
      var book=new OfficeWindow(2,2,2,"EXCEL","");
      var show=new OfficeWindow(3,3,3,"POWERPNT","");
      check(browser.Allows(doc) && browser.Allows(book) && browser.Allows(show) &&
        !browser.Allows(null) && !browser.Allows(doc with {App="OUTLOOK"}) && !browser.Current(doc) &&
        !browser.Current(show),"Nebenbei nur mit erneut geprüftem Vordergrund und unterstütztem Office-Ziel");
      var power=new ForegroundPartner(new(3,3,3,Tool.Slides),"PPTFrameClass",show);
      check(!power.Allows(show) && power.Allows(book) && power.Allows(show with { Handle=4 }) &&
        !power.Allows(show with {Handle=4,Started=9}) && !power.Allows(show with {Handle=0}) &&
        !power.Allows(show with {Handle=4,App="WINWORD"}),"Nur ein zweites Fenster derselben Instanz erlaubt das gleiche Programm");
      var disk=new TextReview(target,body,Environment.TickCount64+10000);
      check(disk.Claim(),"Einmalige Dateifreigabe für Grenztest");
      Reject(()=>disk.CommitBeside(browser,()=>true),"Hintergrundfunktion erteilt keine Dateifreigabe");
      check(!File.Exists(file),"Abbruch hinterlässt keine Datei");
      var approved=new TextReview(target,body,Environment.TickCount64+10000);
      check(approved.Claim(),"Neue Vorschau freigegeben");
      approved.Commit(()=>true);
      Reject(()=>target.Insert("Andere Eingabe",()=>true),"Nachträglich belegte Datei geschützt");
      check(File.ReadAllText(file)==body && dir.GetFiles().Length==1,"Editor-Text und Bereinigung");
      var eml=Path.Combine(dir.FullName,"Entwurf.eml");
      var mail=new DraftFile(eml);
      try
      {
        const string input="Rückfrage\nBcc: test@example.invalid\n\nNur Entwurf";
        int calls=0;
        Reject(()=>mail.Insert(input,()=>++calls==1),"Abbruch vor dem Verschieben der Mail");
        check(!File.Exists(eml) && dir.GetFiles().Length==1,"Kein Rest des abgebrochenen Entwurfs");
        mail.Insert(input,()=>true);
        var parts=File.ReadAllText(eml).Split("\r\n\r\n");
        check(parts.Length==2 && parts[0].StartsWith("X-Unsent: 1\r\n") && !parts[0].Contains("Bcc:") &&
          Encoding.UTF8.GetString(Convert.FromBase64String(parts[1])).ReplaceLineEndings("\n")==input,
          "Empfängerzeilen im Text bleiben Klartext");
        Reject(()=>mail.Insert(body,()=>true),"Vorhandene Mail bleibt erhalten");
        Reject(()=>new DraftFile(eml+".txt"),"Mailformat an Endung gebunden");
      }
      finally { File.Delete(eml); }
      var schedule=Path.Combine(dir.FullName,"Besprechung.ics");
      var meeting=new Slot(DateTime.Today.AddDays(2).AddHours(9),90);
      var invite=new Draft(TaskKind.Calendar,"Termin",meeting.Description,meeting);
      try
      {
        int checks=0;
        Reject(()=>DraftExport.Save(schedule,invite,true,()=>++checks==1),"Abgelaufene Freigabe vor Veröffentlichung der Kalenderdatei");
        Reject(()=>DraftExport.Save(schedule+".txt",invite,true,()=>true),"Termin nur als Kalenderdatei");
        Reject(()=>DraftExport.Save(schedule,invite with { Meeting = meeting with { Start=DateTime.Now.AddHours(-2) } },true,()=>true),
          "Inzwischen vergangener Termin gesperrt");
        check(!File.Exists(schedule) && dir.GetFiles().Length==1,"Kein Rest einer verworfenen Kalenderdatei");
        DraftExport.Save(schedule,invite,true,()=>true);
        string savedCalendar=File.ReadAllText(schedule);
        Reject(()=>DraftExport.Save(schedule,invite,true,()=>true),"Gespeicherter Kalender unverändert");
        check(savedCalendar==File.ReadAllText(schedule) && savedCalendar.Contains("STATUS:TENTATIVE\r\n") && !savedCalendar.Contains("ATTENDEE"),
          "Lokaler Termin ohne Einladung");
        var files=new Draft(TaskKind.Layers,"Ebenen","Bildreferenzen",Manifest:"Bild 1.png\nBild 2.png");
        Reject(()=>DraftExport.Save(schedule+".csv",files,false,()=>true),"Importliste nur als Text");
        DraftExport.Save(schedule+".txt",files,false,()=>true);
        check(File.ReadAllText(schedule+".txt")==files.Manifest,"Importliste unverändert gespeichert");
      }
      finally { File.Delete(schedule); File.Delete(schedule+".txt"); }
      var disabled=new Preferences(file+".state",false);
      disabled.Learn([Tool.Excel,Tool.ParallelOutput],TaskKind.Brief,true);
      disabled.Learn([Tool.Excel,Tool.ParallelOutput],TaskKind.Brief,true);
      check(!File.Exists(file+".state") && disabled.PreferredOutput(Tool.Excel)==null,"Lernen aus bleibt auch während der Sitzung aus");
      var shapes=new Preferences();
      for(int i=0;i<2;i++)shapes.Learn([Tool.Excel,Tool.ParallelOutput],TaskKind.Deck,true,Topic.TimeSeries);
      check(shapes.PreferredOutput(Tool.Excel,Topic.TimeSeries)==TaskKind.Deck &&
        shapes.PreferredOutput(Tool.Excel,Topic.Categories)==null,"Zeitreihen und Kategorien getrennt");
      var preferences=new Preferences();
      preferences.Learn([Tool.Excel,Tool.ParallelOutput],TaskKind.Brief,true);
      check(preferences.PreferredOutput(Tool.Excel)==null,"Keine Vorwahl nach einem Vorgang");
      preferences.Learn([Tool.Excel,Tool.ParallelOutput],TaskKind.Brief,true);
      check(preferences.PreferredOutput(Tool.Excel)==TaskKind.Brief && preferences.PreferredOutput(Tool.Word)==null &&
        preferences.NextKind(Tool.Excel,[TaskKind.Brief],Topic.General)==null,"Vorwahl bleibt bei der Quell-App und in Parallel");
    }
    finally { File.Delete(file);dir.Delete(); }

    Reject(()=>Literature.Terms("mail@example.org"),"Keine Mailadresse in der Recherche");
    Reject(()=>Literature.Terms("passwort geheim"),"Keine erkennbaren Geheimnisse");
    var terms=Literature.Terms("wind power");
    var sample=Encoding.UTF8.GetBytes("""
      {"resultList":{"result":[
        {"id":"1","pmid":"1","source":"MED","title":"Wind power and changes","firstPublicationDate":"2024-01-02"},
        {"id":"2","pmid":"2","source":"MED","title":"Older wind data","firstPublicationDate":"2024-03-05","abstractText":"Wind power increased in region A."},
        {"id":"3","pmid":"3","source":"MED","title":"Newer wind data","firstPublicationDate":"2024-03-06","abstractText":"Wind power decreased in region B."},
        {"id":"4","pmid":"4","source":"MED","title":"Future data","firstPublicationDate":"2027-01-02","abstractText":"Wind power increased in region A."}]}}
      """);
    var sources=Literature.Extract(terms,sample,new(2025,1,1));
    check(sources.Body.Contains("Gegenläufige") && sources.Body.Contains("MED/2") && sources.Body.Contains("MED/3") &&
      !sources.Body.Contains("MED/1") && !sources.Body.Contains("MED/4"),"Belegsatz, Datum und gegenläufige Begriffe");
    var mixed=Literature.Extract(terms,Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(sample)
      .Replace("Wind power increased in region A.","Wind power increased in one place but decreased in another.")
      .Replace("Newer wind data","").Replace("Wind power decreased in region B.","Wind power measurements in other places.")),new(2025,1,1));
    check(!mixed.Body.Contains("Gegenläufige"),"Ein Auszug ist kein Widerspruch zwischen Studien");
    const string record="""
      <PubmedArticleSet><PubmedArticle><MedlineCitation><PMID>2</PMID><Article>
      <ArticleTitle>Older wind data</ArticleTitle><Abstract><AbstractText>Wind <i>power</i> increased in region A.</AbstractText></Abstract>
      </Article></MedlineCitation></PubmedArticle></PubmedArticleSet>
      """;
    WorkItem Pubmed(string xml)=>Literature.Extract(terms,sample,new(2025,1,1),Encoding.UTF8.GetBytes(xml));
    var verified=Pubmed(record);
    var grid=Selection.Read(new object[,]{{"Ort","Ertrag"},{"Nord",12d},{"Süd",9d}},"A1:B3")!;
    var study=ParallelPlan.Prepare(WorkInput.FromOffice(grid,Design.Default)!,default);
    check(study.TextFor(Tool.Word).Kind==TaskKind.Brief,"Word-Befehl bietet zur Excel-Tabelle den Bericht an");
    study.AddSources(verified);
    study.Choose(verified);
    check(ReferenceEquals(study.TextFor(Tool.Word),verified) && study.TextFor(null)==study.TextFor(Tool.Word) &&
      !study.CanRevise && !study.CanAsk,"Die gewählten Fundstellen bleiben auch beim Word-Befehl sichtbar");
    study.Follow(Tool.Mail);
    study.Revise("Bitte prüft diese Änderungen vor dem Termin.");
    check(study.Output(study.TextFor(Tool.Word))==study.ForExport && study.TextFor(Tool.Excel)==study.Current,
      "Geänderter Mailentwurf aus Excel gilt auch für das gesprochene Textziel");
    check(verified.Body.Contains("pubmed.ncbi.nlm.nih.gov/2/") && !verified.Body.Contains("MED/3"),
      "Nur in PubMed wiedergefundene Belegsätze");
    Reject(()=>Pubmed(record.Replace("region A","region B")),"Geänderter Beleg abgewiesen");
    Reject(()=>Pubmed(record.Replace("Older wind","Other wind")),"Unpassender Titel abgewiesen");
    Reject(()=>Pubmed(record.Replace("</Article>","<PublicationTypeList><PublicationType>Retracted Publication</PublicationType></PublicationTypeList></Article>")),
      "Widerrufene Publikation abgewiesen");
    var first=ParallelChecks.Demo();
    var second=ParallelChecks.Demo();
    var held=new ParkedTarget(1,first.Current,new TextReview(new EditorFile(file),body,Environment.TickCount64+10000),first,first.Edition(first.Current));
    check(held.Current(first),"Vorgemerktes Ziel ist aktuell");
    var job=new ParallelJob(1,first,[]);
    check(!job.Park(held),"Vorgemerkte Textdatei ist kein Office-Ziel");
    var word=new Reservation(first.Current,first,first.Edition(first.Current),Tool.Word);
    var excel=word with { App=Tool.Excel };
    var slides=word with { App=Tool.Slides };
    check(job.Park(word) && job.Park(excel) && job.Park(slides) && job.Parked.Count==3,
      "Drei unabhängige Office-Ziele im selben Auftrag");
    var other=new ParallelJob(9999,second,[]);
    JobDirection? Request(string action)=>JobDirection.Resolve([job,other],job,action);
    check(ReferenceEquals(Request("target-excel")?.Reservation,excel) &&
      ReferenceEquals(Request("job:1:target-word")?.Reservation,word) &&
      ReferenceEquals(Request("target-slides")?.Reservation,slides) && job.Parked.Count==3,
      "Benanntes Ziel nur zur Vorschau auflösen, Fristen und Vormerkungen erhalten");
    check(Request("job:9999:target-slides") is { Job:var chosen,Target:Tool.Slides,Reservation:null } &&
      chosen==other && Request("job:2:target-word")==null && Request("target-browser")==null &&
      Request("job:1:target-excel:write")==null,"Fehlendes Ziel weicht nie auf anderen Auftrag oder andere App aus");
    other.Discard();
    check(!job.Park(excel with { Left=0 }) && !job.Park(excel with { App=Tool.Browser }) &&
      !job.Park(new Reservation(second.Current,second,second.Edition(second.Current),Tool.Excel)) &&
      job.Parked.Count==3,"Abgelaufenes, fremdes oder ungeeignetes Ziel ersetzt keine Vormerkung");
    var next=excel with {};
    check(job.Park(next) && !job.Forget(excel) && ReferenceEquals(job.Parked[^1],next) &&
      job.Parked.Count==3,"Früherer Klick oder Timer verwirft kein gleichlautendes Ersatzziel");
    check(job.Forget(next) && !job.Forget(next) && job.Parked.SequenceEqual([word,slides]),
      "Nur das gewählte Ziel aus dem Auftrag nehmen");
    var lifetime=job.Lifetime;
    job.Cancel();
    check(job.Parked.SequenceEqual([word,slides]) && !lifetime.IsCancellationRequested,"Rechercheabbruch lässt die Ziele bestehen");
    job.Discard();
    check(job.Parked.Count==0 && lifetime.IsCancellationRequested && !job.Park(word),
      "Löschen gibt alle geparkten Ziele frei und sperrt verspätetes Parken");
    first.Note="Neue Ergänzung";
    check(!held.Current(first),"Überholter Beitrag entwertet das Ziel");
    first.Note="";
    check(!held.Current(first) && !held.Current(second),
      "Rücknahme einer Notiz und gleichlautender anderer Auftrag erneuern keine Freigabe");
    var reviewPlan=ParallelChecks.Demo();
    reviewPlan.Follow(Tool.Mail);
    var message=reviewPlan.Current;
    var saved=new ParkedTarget(1,message,held.Review,reviewPlan,reviewPlan.Edition(message));
    var concurrent=new ParallelJob(3,reviewPlan,[]);
    var mailTarget=new Reservation(message,reviewPlan,reviewPlan.Edition(message),Tool.Word);
    check(concurrent.Park(mailTarget),"Mailtext für Word vorgemerkt");
    reviewPlan.Follow(Tool.Notes);
    var tasks=reviewPlan.Current;
    check(concurrent.Park(new Reservation(tasks,reviewPlan,reviewPlan.Edition(tasks),Tool.Excel)),
      "Aufgaben zusätzlich für Excel vorgemerkt");
    reviewPlan.Revise("Aufgaben bis Mittwoch wieder vorlegen.");
    check(concurrent.Prune() && ReferenceEquals(concurrent.Parked.Single(),mailTarget),
      "Entwurfsänderung entwertet nur die betroffene Ausgabe");
    check(saved.Current(reviewPlan),"Bearbeitung anderer Ausgabe lässt das Mailziel bestehen");
    reviewPlan.Follow(Tool.Mail);
    reviewPlan.Revise("Bitte stattdessen am Freitag prüfen.");
    reviewPlan.Revise(message.Body);
    check(concurrent.Prune() && concurrent.Parked.Count==0,
      "Wiederhergestellte Fassung benötigt weiterhin neue Zielprüfung");
    check(!saved.Current(reviewPlan) && reviewPlan.ForExport==message && !reviewPlan.HasEdit,
      "Ändern und Zurücksetzen erneuert keine alte Einfügefreigabe");
    first.Begin(1);
    second.Begin(2);
    first.AddSources(sources);
    check(!second.Resolve(1,body) && first.Resolve(1,body) && second.Variant==null &&
      first.Current!=sources && !second.Items.Contains(sources),"Recherche und Antworten bleiben beim ursprünglichen Auftrag");
    var before=first.Current;
    var primary=new ParallelJob(2,first,[]);
    var neighbor=new ParallelJob(5,second,[]);
    var list=new[]{primary,neighbor};
    JobDirection? Direction(string action)=>JobDirection.Resolve(list,primary,action);
    check(Direction("job:5:mail") is { Job:var found, Draft.Kind:TaskKind.Reply } &&
      found==neighbor && Direction("tasks")?.Draft?.Kind==TaskKind.Tasks &&
      Direction("job:2:original")?.Draft?.Name=="Original" && first.Current==before,
      "Ausgabe pro Auftragsnummer eindeutig, reine Auflösung ohne Wechsel");
    check(Direction("next-job")?.Job==neighbor && Direction("previous-job")?.Job==neighbor &&
      JobDirection.Resolve(list,neighbor,"next-job")?.Job==primary &&
      Direction("job:1")==null && Direction("table")==null,
      "Wechsel überspringt entfernte Nummern und erfindet keine Tabelle");
    using var search1=new CancellationTokenSource();
    using var search2=new CancellationTokenSource();
    primary.Search=search1;neighbor.Search=search2;
    var stop=Direction("job:5:stop-search");
    stop?.Job.Cancel();
    check(stop?.Action=="stop-search" && search2.IsCancellationRequested && !search1.IsCancellationRequested &&
      primary.Search==search1,"Gezielt die Recherche des zweiten Auftrags stoppen");
    var latest=sources with { Body="Zweite geprüfte Recherche" };
    first.AddSources(latest);
    check(Direction("sources")?.Draft==latest && Direction("job:5:sources")==null,
      "Aktuellste Fundstellen sind an den richtigen Auftrag gebunden");
    foreach(var bad in new[]{"job:0","job:02","job:2:save","job:5:resume","job:2:approve","job:5:mail:send",
      "job:2:next-job","job:2:search","job:２","send","write","approve","start","search"})
      check(Direction(bad)==null,"Unzulässige Auftragsanweisung verworfen · "+bad);
    primary.Discard();neighbor.Discard();
  }
}
