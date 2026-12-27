using GhostCursor;
using System.IO;
using System.Text;

internal static class TargetChecks
{
  internal static void Run(Action<bool,string> check)
  {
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
      var target=new EditorFile(file);
      var expired=new TextReview(target,body,Environment.TickCount64);
      check(!expired.Claim(),"Abgelaufene Textfreigabe");
      var ready=new TextReview(target,body,Environment.TickCount64+10000);
      Reject(()=>ready.Commit(()=>true),"Schreiben ohne Freigabe gesperrt");
      check(ready.Claim() && !ready.Claim(),"Genau eine Freigabe pro Text");
      Reject(()=>ready.Commit(()=>false),"Abbruch vor dem Dateizugriff");
      Reject(()=>ready.Commit(()=>true),"Verbrauchte Freigabe bleibt ungültig");
      Reject(()=>new EditorFile(file+".cmd"),"Nur Textdateien");
      check(!File.Exists(file),"Abbruch hinterlässt keine Datei");
      var approved=new TextReview(target,body,Environment.TickCount64+10000);
      check(approved.Claim(),"Neue Vorschau freigegeben");
      approved.Commit(()=>true);
      Reject(()=>target.Insert("Andere Eingabe",()=>true),"Nachträglich belegte Datei geschützt");
      check(File.ReadAllText(file)==body && dir.GetFiles().Length==1,"Editor-Text und Bereinigung");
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
    var first=ParallelChecks.Demo();
    var second=ParallelChecks.Demo();
    first.Begin(1);
    second.Begin(2);
    first.AddSources(sources);
    check(!second.Resolve(1,body) && first.Resolve(1,body) && second.Variant==null &&
      first.Current!=sources && !second.Items.Contains(sources),"Recherche und Antworten bleiben beim ursprünglichen Auftrag");
  }
}
