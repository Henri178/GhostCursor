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
    check(verified.Body.Contains("pubmed.ncbi.nlm.nih.gov/2/") && !verified.Body.Contains("MED/3"),
      "Nur in PubMed wiedergefundene Belegsätze");
    Reject(()=>Pubmed(record.Replace("region A","region B")),"Geänderter Beleg abgewiesen");
    Reject(()=>Pubmed(record.Replace("Older wind","Other wind")),"Unpassender Titel abgewiesen");
    Reject(()=>Pubmed(record.Replace("</Article>","<PublicationTypeList><PublicationType>Retracted Publication</PublicationType></PublicationTypeList></Article>")),
      "Widerrufene Publikation abgewiesen");
    var first=ParallelChecks.Demo();
    var second=ParallelChecks.Demo();
    var held=new ParkedTarget(1,first.Current,new TextReview(new EditorFile(file),body,Environment.TickCount64+10000),"",null);
    check(held.Current(first),"Vorgemerktes Ziel ist aktuell");
    var job=new ParallelJob(1,first,[]) { Parked=held };
    var lifetime=job.Lifetime;
    job.Cancel();
    check(job.Parked==held && !lifetime.IsCancellationRequested,"Rechercheabbruch lässt das Ziel bestehen");
    job.Discard();
    check(job.Parked==null && lifetime.IsCancellationRequested,"Löschen gibt das geparkte Ziel frei");
    first.Note="Neue Ergänzung";
    check(!held.Current(first),"Überholter Beitrag entwertet das Ziel");
    first.Begin(1);
    second.Begin(2);
    first.AddSources(sources);
    check(!second.Resolve(1,body) && first.Resolve(1,body) && second.Variant==null &&
      first.Current!=sources && !second.Items.Contains(sources),"Recherche und Antworten bleiben beim ursprünglichen Auftrag");
  }
}
