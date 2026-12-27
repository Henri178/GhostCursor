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

  internal static async Task<WorkItem> Search(string query,CancellationToken cancel)
  {
    var terms=Terms(query);
    var filter=string.Join(" AND ",terms.Select(t=>"ABSTRACT:\""+t+"\""))+" AND SRC:MED";
    var url="https://www.ebi.ac.uk/europepmc/webservices/rest/search?format=json&resultType=core&pageSize=10&query=";
    using var response=await Client.GetAsync(url+Uri.EscapeDataString(filter),cancel);
    response.EnsureSuccessStatusCode();
    var bytes=await response.Content.ReadAsByteArrayAsync(cancel);
    cancel.ThrowIfCancellationRequested();
    var date=DateOnly.FromDateTime(DateTime.UtcNow);
    var items=Candidates(terms,bytes,date);
    if(items.Count==0)throw new InvalidOperationException();
    // Only validated public numerical identifiers leave this process here.
    var ids=string.Join(",",items.Select(x=>x.Id));
    const string records="https://eutils.ncbi.nlm.nih.gov/entrez/eutils/efetch.fcgi?db=pubmed&retmode=xml&id=";
    using var check=await Client.GetAsync(records+ids,cancel);
    check.EnsureSuccessStatusCode();
    var xml=await check.Content.ReadAsByteArrayAsync(cancel);
    cancel.ThrowIfCancellationRequested();
    return Report(terms,Verified(items,xml),date,true);
  }

  private sealed record Paper(string Id,string Title,string Quote,DateOnly Published);
  internal static WorkItem Extract(string[] terms,byte[] bytes,DateOnly today,byte[]? xml=null)
  {
    var items=Candidates(terms,bytes,today);
    return Report(terms,xml==null?items:Verified(items,xml),today,xml!=null);
  }

  private static List<Paper> Verified(List<Paper> items,byte[] xml)
  {
    using var stream=new MemoryStream(xml);
    using var reader=XmlReader.Create(stream,new XmlReaderSettings
    {
      DtdProcessing=DtdProcessing.Ignore,XmlResolver=null,MaxCharactersInDocument=1_500_000
    });
    var records=XDocument.Load(reader).Root?.Elements("PubmedArticle")
      .Select(p=>p.Element("MedlineCitation")).OfType<XElement>().ToArray()??[];
    static string Normal(string text)=>Regex.Replace(text.Normalize(),@"\s+"," ").Trim();
    bool Matches(Paper paper)
    {
      var matches=records.Where(c=>c.Element("PMID")?.Value==paper.Id).ToArray();
      if(matches.Length!=1 || matches[0].Element("Article") is not {} article)return false;
      if(matches[0].Descendants("CommentsCorrections").Any(c=>(string?)c.Attribute("RefType") is
           "RetractionIn" or "RetractionOf" or "ExpressionOfConcernIn") ||
         article.Descendants("PublicationType").Any(t=>t.Value.Contains("Retract",StringComparison.OrdinalIgnoreCase)))return false;
      var title=Normal(article.Element("ArticleTitle")?.Value??"");
      return title.Equals(Normal(paper.Title),StringComparison.OrdinalIgnoreCase) &&
        article.Element("Abstract")?.Elements("AbstractText").Any(t=>Normal(t.Value).Contains(Normal(paper.Quote),StringComparison.Ordinal))==true;
    }
    return items.Where(Matches).ToList();
  }

  private static List<Paper> Candidates(string[] terms,byte[] bytes,DateOnly today)
  {
    using var json=JsonDocument.Parse(bytes);
    var sources=new List<Paper>();
    var ids=new HashSet<string>();
    foreach(var item in json.RootElement.GetProperty("resultList").GetProperty("result").EnumerateArray())
    {
      string Field(string key)=>item.TryGetProperty(key,out var v) && v.ValueKind==JsonValueKind.String?v.GetString()!:"";
      string Clean(string value)=>Regex.Replace(WebUtility.HtmlDecode(Regex.Replace(value,"<[^>]{1,120}>"," ")),@"\s+"," ").Trim();
      string id=Field("pmid"),title=Clean(Field("title")),excerpt=Clean(Field("abstractText"));
      if(Field("source")!="MED" || !Regex.IsMatch(id,@"^[1-9][0-9]{0,9}$") || Field("id")!=id ||
        !DateOnly.TryParseExact(Field("firstPublicationDate"),"yyyy-MM-dd",CultureInfo.InvariantCulture,
          DateTimeStyles.None,out var date) || date>today || !Drafts.Allowed(title) || title.Length is <3 or >300 ||
        Regex.IsMatch(item.GetRawText(),@"retracted publication|retraction of publication",RegexOptions.IgnoreCase) ||
        ids.Contains(id))continue;
      int Score(string sentence)=>terms.Count(t=>Regex.IsMatch(sentence,@"\b"+Regex.Escape(t)+@"\b",RegexOptions.IgnoreCase));
      if(Score(excerpt)!=terms.Length)continue;
      var line=Regex.Split(excerpt,@"(?<=[.!?])\s+").Where(s=>s.Length is >=25 and <=420 && Drafts.Allowed(s) && Score(s)>0)
        .OrderByDescending(Score).FirstOrDefault();
      if(line==null)continue;
      ids.Add(id);
      sources.Add(new(id,title,line,date));
      if(sources.Count==10)break;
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
      sources.Add($"[{n}] {item.Title} ({item.Published:yyyy-MM-dd})\n„{item.Quote}“\nhttps://europepmc.org/article/MED/{item.Id}"+
        (verified?$"\nhttps://pubmed.ncbi.nlm.nih.gov/{item.Id}/":""));
    }
    if(sources.Count==0)throw new InvalidOperationException();
    var hint=positive>0 && negative>0?$"Gegenläufige Begriffe in [{positive}] und [{negative}]. Messgrößen, Zeiträume und Gruppen vergleichen.":
      "Ausschnitte aus Abstracts. Aussage und Kontext im Original prüfen.";
    if(verified)hint="Titel und Belegsatz mit PubMed abgeglichen. Beide Datenbanken zeigen dieselbe Studie.\n"+hint;
    return new("Fundstellen",TaskKind.Notes,$"Europe PMC · {string.Join(" ",terms)} · Abruf {today:yyyy-MM-dd}\n{hint}\n\n"+
      string.Join("\n\n",sources));
  }
}
