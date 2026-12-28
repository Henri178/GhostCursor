using System.Globalization;
using System.Net;
using System.Net.Http;
using System.IO;
using System.Xml;
using System.Xml.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace GhostCursor;

internal static class Literature
{
  private static readonly HttpClient Client=new(new HttpClientHandler
  {
    AllowAutoRedirect=false,UseCookies=false,UseDefaultCredentials=false
  }) { Timeout=TimeSpan.FromSeconds(18),MaxResponseContentBufferSize=1_500_000 };

  internal static string[] Terms(string query)
  {
    if(!Regex.IsMatch(query,@"\A[\p{L}\d -]{3,80}\z") || !Drafts.Allowed("Suche "+query))
      throw new ArgumentException();
    var terms=query.Split(' ',StringSplitOptions.RemoveEmptyEntries).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    if(terms.Length is <1 or >6 || terms.Any(t=>t.Length<2 || !t.Any(char.IsLetter)))throw new ArgumentException();
    return terms;
  }

  internal static Task<WorkItem> Search(string query,CancellationToken cancel)=>Search(query,cancel,Client);
  internal static async Task<WorkItem> Search(string query,CancellationToken cancel,HttpClient client)
  {
    var terms=Terms(query);
    var filter=string.Join(" AND ",terms.Select(t=>"ABSTRACT:\""+t+"\""))+" AND SRC:MED";
    var url="https://www.ebi.ac.uk/europepmc/webservices/rest/search?format=json&resultType=core&pageSize=10&query=";
    var bytes=await LiteratureAccess.Read(client,url+Uri.EscapeDataString(filter),false,cancel).ConfigureAwait(false);
    cancel.ThrowIfCancellationRequested();
    var date=DateOnly.FromDateTime(DateTime.UtcNow);
    List<Paper> items;
    try { items=Candidates(terms,bytes,date); }
    catch(Exception e) when(e is JsonException or InvalidOperationException or KeyNotFoundException or ArgumentException)
    { throw new LiteratureIssue("Europe PMC · Antwort nicht lesbar"); }
    if(items.Count==0)throw new LiteratureIssue("Kein passender Auszug · Suchwörter ändern");
    // Only validated public numerical identifiers leave this process here.
    var ids=string.Join(",",items.Select(x=>x.Id));
    const string records="https://eutils.ncbi.nlm.nih.gov/entrez/eutils/efetch.fcgi?db=pubmed&retmode=xml&id=";
    var xml=await LiteratureAccess.Read(client,records+ids,true,cancel).ConfigureAwait(false);
    cancel.ThrowIfCancellationRequested();
    List<Paper> verified;
    try { verified=Verified(items,xml,terms); }
    catch(Exception e) when(e is XmlException or InvalidOperationException or ArgumentException)
    { throw new LiteratureIssue("PubMed · Antwort nicht lesbar"); }
    cancel.ThrowIfCancellationRequested();
    if(verified.Count==0)throw new LiteratureIssue("PubMed · Kein übereinstimmender Beleg");
    return Report(terms,verified,date,true);
  }

  private sealed record Paper(string Id,string Title,string[] Quotes,DateOnly Published,string Electronic="")
  {
    internal string Quote=>Quotes[0];
  }
  private static string Normal(string text)=>Regex.Replace(text.Normalize(),@"\s+"," ").Trim();
  private static IEnumerable<string> Sentences(string text)=>Regex.Split(Normal(text),
      @"(?<!\b(?:Dr|Mr|Prof|Fig|al|etc|vs|e\.g|i\.e)\.)(?<=[.!?])\s+",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant)
    .Where(s=>s.Length is >=25 and <=420 && s[^1] is '.' or '!' or '?' && Drafts.Allowed(s));
  private static int Score(string sentence,string[] terms)=>terms.Count(t=>Regex.IsMatch(sentence,
    @"\b"+Regex.Escape(t)+@"\b",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant));
  private static string Iso(DateOnly date)=>date.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);

  // An electronic date can differ from the first-publication date. It
  // never substitutes a print issue, indexing timestamp or missing day.
  private static string Electronic(XElement article)
  {
    var dates=article.Elements("ArticleDate").Where(x=>(string?)x.Attribute("DateType")=="Electronic").ToArray();
    if(dates.Length!=1)return "";
    var value=string.Join("-",new[]{"Year","Month","Day"}.Select(key=>dates[0].Element(key)?.Value));
    return DateOnly.TryParseExact(value,"yyyy-M-d",CultureInfo.InvariantCulture,DateTimeStyles.None,out var date)?Iso(date):"";
  }
  internal static WorkItem Extract(string[] terms,byte[] bytes,DateOnly today,byte[]? xml=null)
  {
    var items=Candidates(terms,bytes,today);
    return Report(terms,xml==null?items:Verified(items,xml,terms),today,xml!=null);
  }

  private static List<Paper> Verified(List<Paper> items,byte[] xml,string[] terms)
  {
    using var stream=new MemoryStream(xml);
    using var reader=XmlReader.Create(stream,new XmlReaderSettings
    {
      DtdProcessing=DtdProcessing.Ignore,XmlResolver=null,MaxCharactersInDocument=1_500_000
    });
    var records=XDocument.Load(reader).Root?.Elements("PubmedArticle")
      .Select(p=>p.Element("MedlineCitation")).OfType<XElement>().ToArray()??[];
    var verified=new List<Paper>();
    foreach(var paper in items)
    {
      var matches=records.Where(c=>c.Element("PMID")?.Value==paper.Id).ToArray();
      if(matches.Length!=1 || matches[0].Element("Article") is not {} article)continue;
      if(matches[0].Descendants("CommentsCorrections").Any(c=>(string?)c.Attribute("RefType") is
           "RetractionIn" or "RetractionOf" or "ExpressionOfConcernIn" or "ExpressionOfConcernFor") ||
         article.Descendants("PublicationType").Any(t=>Regex.IsMatch(t.Value,
           "Retract|Expression of Concern",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant)))continue;
      var title=Normal(article.Element("ArticleTitle")?.Value??"");
      if(!title.Equals(paper.Title,StringComparison.OrdinalIgnoreCase) || article.Element("Abstract") is not {} summary)continue;
      string[] sections=summary.Elements("AbstractText").Select(t=>Normal(t.Value)).ToArray();
      if(Score(string.Join(" ",sections),terms)!=terms.Length)continue;
      // Substrings can omit a negation or attribution in the same sentence.
      var sentences=sections.SelectMany(Sentences).ToHashSet(StringComparer.Ordinal);
      if(paper.Quotes.FirstOrDefault(sentences.Contains) is {} quote)
        verified.Add(paper with {Quotes=[quote],Electronic=Electronic(article)});
    }
    return verified;
  }

  private static List<Paper> Candidates(string[] terms,byte[] bytes,DateOnly today)
  {
    using var json=JsonDocument.Parse(bytes);
    var sources=new List<Paper>();
    var results=json.RootElement.GetProperty("resultList").GetProperty("result");
    if(results.GetArrayLength()>10)throw new InvalidOperationException();
    var ids=new HashSet<string>();
    foreach(var item in results.EnumerateArray())
    {
      string Field(string key)=>item.TryGetProperty(key,out var v) && v.ValueKind==JsonValueKind.String?v.GetString()!:"";
      string Clean(string value)=>Normal(WebUtility.HtmlDecode(Regex.Replace(
        Regex.Replace(value,@"</?(?:b|i|em|strong|sup|sub)>","",RegexOptions.IgnoreCase),"<[^>]{1,120}>"," ")));
      string id=Field("pmid"),title=Clean(Field("title")),excerpt=Clean(Field("abstractText"));
      if(Field("source")!="MED" || !Regex.IsMatch(id,@"\A[1-9][0-9]{0,9}\z") || Field("id")!=id)continue;
      if(!ids.Add(id))
      {
        sources.RemoveAll(x=>x.Id==id);
        continue;
      }
      if(!DateOnly.TryParseExact(Field("firstPublicationDate"),"yyyy-MM-dd",CultureInfo.InvariantCulture,
          DateTimeStyles.None,out var date) || date>today || !Drafts.Allowed(title) || title.Length is <3 or >300 ||
        Regex.IsMatch(item.GetRawText(),@"retracted publication|retraction of publication|expression of concern",RegexOptions.IgnoreCase) ||
        Score(excerpt,terms)!=terms.Length)continue;
      var lines=Sentences(excerpt).Select(text=>(text,score:Score(text,terms))).Where(s=>s.score>0)
        .OrderByDescending(s=>s.score).Take(12).Select(s=>s.text).ToArray();
      if(lines.Length>0)sources.Add(new(id,title,lines,date));
    }
    return sources;
  }

  private static WorkItem Report(string[] terms,List<Paper> items,DateOnly today,bool verified)
  {
    var sources=new List<string>();
    int positive=0,negative=0;
    foreach(var item in items.Take(3))
    {
      int n=sources.Count+1;
      bool Has(string pattern)=>Regex.IsMatch(item.Quote,pattern,RegexOptions.IgnoreCase);
      bool up=Has(@"\b(increased|higher|positive association)\b");
      bool down=Has(@"\b(decreased|lower|negative association)\b");
      if(up!=down && !Has(@"\b(no|not|neither|without|unlikely|non-significant)\b"))
      {
        if(up)positive=n;
        else negative=n;
      }
      var date=Iso(item.Published);
      var dates=item.Electronic==""?$"Europe PMC · {date}":item.Electronic==date?$"Europe PMC und PubMed online · {date}":
        $"Datumsangaben prüfen · Europe PMC {date} · PubMed online {item.Electronic}";
      sources.Add($"[{n}] {item.Title}\n{dates}\n„{item.Quote}“\nhttps://europepmc.org/article/MED/{item.Id}"+
        (verified?$"\nhttps://pubmed.ncbi.nlm.nih.gov/{item.Id}/":""));
    }
    if(sources.Count==0)throw new InvalidOperationException();
    var hint=positive>0 && negative>0?$"Gegenläufige Begriffe in [{positive}] und [{negative}]. Messgrößen, Zeiträume und Gruppen vergleichen.":
      "Ausschnitte aus Abstracts. Aussage und Kontext im Original prüfen.";
    if(verified)hint="Titel und Belegsatz mit PubMed abgeglichen. Beide Datenbanken zeigen dieselbe Studie.\n"+hint;
    return new("Fundstellen",TaskKind.Notes,$"Europe PMC · {string.Join(" ",terms)} · Abruf {Iso(today)}\n{hint}\n\n"+
      string.Join("\n\n",sources));
  }
}
