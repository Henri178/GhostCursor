using GhostCursor;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;

internal static class LiteratureChecks
{
  private const string Sentence="Wind power increased at all three sites.";
  private const string Title="Observations from a wind farm";
  private static readonly DateOnly Today=new(2025,3,7);
  private static byte[] Index(string text=Sentence,string id="17",bool duplicate=false)
  {
    var item=new {id,pmid=id,source="MED",title=Title,firstPublicationDate="2024-01-02",abstractText=text};
    return JsonSerializer.SerializeToUtf8Bytes(new {resultList=new {result=duplicate?new[]{item,item}:[item]}});
  }
  private static string Record(string text=Sentence,string day="02",string extra="")=>$"""
    <PubmedArticleSet><PubmedArticle><MedlineCitation>
    <PMID>17</PMID><Article><ArticleTitle>{Title}</ArticleTitle>
    <ArticleDate DateType="Electronic"><Year>2024</Year><Month>01</Month><Day>{day}</Day></ArticleDate>
    <Abstract><AbstractText>{text}</AbstractText></Abstract>
    </Article>{extra}</MedlineCitation></PubmedArticle></PubmedArticleSet>
    """;

  internal static WorkItem Example()
  {
    var demo=Literature.Extract(Literature.Terms("wind power"),Index(),Today,Encoding.UTF8.GetBytes(Record()));
    return demo with { Body="Testdaten für die lokale Prüfung · Kennungen und Zitate sind erfunden\n"+demo.Body };
  }

  internal static void Run(Action<bool,string> check)
  {
    var terms=Literature.Terms("wind power");
    WorkItem? Lookup(string xml,byte[]? index=null)
    {
      try { return Literature.Extract(terms,index??Index(),Today,Encoding.UTF8.GetBytes(xml)); }
      catch(InvalidOperationException) { return null; }
    }

    check(Lookup(Record("This study rejects the claim that "+Sentence))==null,
      "Ein widersprochener Satzteil ist kein bestätigter Beleg");
    check(Lookup(Record("First result. "+Sentence+" More details."))?.Body.Contains(Sentence)==true,
      "Vollständiger Satz innerhalb des Abstracts");
    check(Lookup(Record(Sentence+"2 A footnote changes this passage."))==null,
      "Kein Zitat aus dem Inneren eines Wortes");
    check(Lookup(Record(),Index(duplicate:true))==null,"Keine doppelte Kennung im Suchergebnis");
    check(Lookup(Record(),Index(id:"17\n"))==null,"Nur die exakte numerische Kennung");
    check(Lookup(Record(extra:"<CommentsCorrectionsList><CommentsCorrections RefType=\"ExpressionOfConcernFor\"/></CommentsCorrectionsList>"))==null,
      "Ein eigener Warnhinweis ist kein verwendbarer Beleg");
    check(Lookup(Record(day:"01"))?.Body.Contains("2024-01-01")==true,
      "Abweichendes elektronisches Datum sichtbar machen");
    check(Lookup(Record(day:"55"))?.Body.Contains("2024-01-55")==false,
      "Keine ungültigen Kalendertage übernehmen");
    check(Lookup(Record(Sentence.Replace("power","<i>power</i>")))?.Body.Contains("2024-01-02")==true,
      "PubMed-Formatierung verdeckt den datierten Beleg nicht");
    var other="Wind power was measured at the northern site.";
    check(Lookup(Record(other),Index(Sentence+" "+other))?.Body.Contains(other)==true,
      "Nur den tatsächlich bestätigten Satz desselben Abstracts verwenden");
    check(Lookup(Record(other),Index("Wind power was measured."))==null,"Abweichenden Beleg verwerfen");
    Transport(check).GetAwaiter().GetResult();
  }

  private sealed class Service(Func<int,HttpResponseMessage> respond) : HttpMessageHandler
  {
    internal List<Uri> Visits=[];
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken cancel)
    {
      cancel.ThrowIfCancellationRequested();
      if(request.Method!=HttpMethod.Get || request.Content!=null || request.RequestUri?.Scheme!="https")
        throw new Exception("Nur öffentliche HTTPS-Abrufe ohne Nutzdaten");
      Visits.Add(request.RequestUri);
      return Task.FromResult(respond(Visits.Count));
    }
  }

  private static async Task Transport(Action<bool,string> check)
  {
    const string terms="wind power";
    static HttpResponseMessage Reply(byte[] data)=>new(HttpStatusCode.OK) { Content=new ByteArrayContent(data) };
    static HttpResponseMessage Xml()=>Reply(Encoding.UTF8.GetBytes(Record()));
    static HttpResponseMessage Error(int code)=>new((HttpStatusCode)code) { Content=new StringContent("PRIVATE-DIAGNOSTIC") };
    async Task<(string,List<Uri>)> Try(Func<int,HttpResponseMessage> respond,CancellationToken cancel=default,string query=terms)
    {
      var handler=new Service(respond);
      using var client=new HttpClient(handler);
      try { return ((await Literature.Search(query,cancel,client).ConfigureAwait(false)).Body,handler.Visits); }
      catch(OperationCanceledException) when(cancel.IsCancellationRequested) { return ("Stopp",handler.Visits); }
      catch(Exception error) { return (error.Message,handler.Visits); }
    }
    var (result,requests)=await Try(i=>i switch {1=>Error(503),2=>Reply(Index()),3=>Error(500),_=>Xml()});
    check(result.Contains(Sentence) && requests.Count==4 && requests[0]==requests[1] && requests[2]==requests[3] &&
      requests[0].Host=="www.ebi.ac.uk" && requests[2].AbsoluteUri=="https://eutils.ncbi.nlm.nih.gov/entrez/eutils/efetch.fcgi?db=pubmed&retmode=xml&id=17",
      "Nach einem kurzzeitigen Ausfall nur denselben Abruf einmal wiederholen");
    var (down,twice)=await Try(_=>Error(503));
    check(twice.Count==2 && down.Contains("Europe PMC") && !down.Contains("PRIVATE") && !down.Contains(terms),
      "Dauerhafter Dienstausfall bleibt begrenzt und ohne Antworttext");
    var (limited,quota)=await Try(i=>i==1?Reply(Index()):Error(429));
    check(quota.Count==2 && limited.Contains("PubMed") && limited.Contains("später") && !limited.Contains(Sentence),
      "Bei Drosselung weder automatisch erneut anfragen noch ungeprüfte Belege ausgeben");
    var (wait,delay)=await Try(_=>{
      var response=Error(503);
      response.Headers.RetryAfter=new(TimeSpan.FromMinutes(5));
      return response;
    });
    check(delay.Count==1 && wait.Contains("später"),"Lange Wartefrist des Dienstes einhalten");
    var (moved,once)=await Try(_=>Error(302));
    check(once.Count==1 && moved.Contains("Europe PMC"),"Keine Weiterleitung wiederholen");
    var (malformed,invalid)=await Try(_=>Reply("PRIVATE-DIAGNOSTIC"u8.ToArray()));
    check(invalid.Count==1 && malformed.Contains("Europe PMC") && !malformed.Contains("PRIVATE"),
      "Ungültige Dienstantwort ohne Rohdaten melden");
    var (empty,noResult)=await Try(_=>Reply(Index("We found no relevant results here.")));
    check(noResult.Count==1 && empty.Contains("Suchwörter"),"Bei fehlenden Treffern den Suchbegriff ändern können");
    var (mismatch,unverified)=await Try(i=>i==1?Reply(Index()):Reply(Encoding.UTF8.GetBytes(Record("Wind power decreased at all three sites."))));
    check(unverified.Count==2 && mismatch.Contains("PubMed") && !mismatch.Contains(Sentence),"Fehlende Bestätigung vom Dienstausfall unterscheiden");
    var (timedOut,attempts)=await Try(_=>throw new TaskCanceledException("PRIVATE-DIAGNOSTIC"));
    check(attempts.Count==2 && timedOut.Contains("Europe PMC") && timedOut.Contains("Zeit"),"Zeitüberschreitung mit Dienstnamen melden");
    using var stop=new CancellationTokenSource();
    var (cancelled,beforeStop)=await Try(_=>{stop.CancelAfter(50);return Error(502);},stop.Token);
    check(cancelled=="Stopp" && beforeStop.Count==1,"Stopp verhindert den zweiten Abruf während der Wartezeit");
    var (_,nothing)=await Try(_=>Xml(),stop.Token);
    check(nothing.Count==0,"Kein Abruf nach Abbruch");
    var (_,rejected)=await Try(_=>Xml(),default,"mail@example.org");
    check(rejected.Count==0,"Bei ungültiger Eingabe wird kein Dienst kontaktiert");
  }
}
