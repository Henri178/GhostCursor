using System.Globalization;
using System.Net;
using System.Net.Http;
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
    return Extract(terms,bytes,DateOnly.FromDateTime(DateTime.UtcNow));
  }

  internal static WorkItem Extract(string[] terms,byte[] bytes,DateOnly today)
  {
    using var json=JsonDocument.Parse(bytes);
    var sources=new List<string>();
    var ids=new HashSet<string>();
    bool positive=false,negative=false;
    foreach(var item in json.RootElement.GetProperty("resultList").GetProperty("result").EnumerateArray())
    {
      string Field(string key)=>item.TryGetProperty(key,out var v) && v.ValueKind==JsonValueKind.String?v.GetString()!:"";
      string Clean(string value)=>Regex.Replace(WebUtility.HtmlDecode(Regex.Replace(value,"<[^>]{1,120}>"," ")),@"\s+"," ").Trim();
      string id=Field("pmid"),title=Clean(Field("title")),excerpt=Clean(Field("abstractText"));
      if(Field("source")!="MED" || !Regex.IsMatch(id,@"^[1-9][0-9]{0,9}$") || Field("id")!=id ||
        !DateOnly.TryParseExact(Field("firstPublicationDate"),"yyyy-MM-dd",CultureInfo.InvariantCulture,
          DateTimeStyles.None,out var date) || date>today || !Drafts.Allowed(title) || title.Length>300 ||
        Regex.IsMatch(item.GetRawText(),@"retracted publication|retraction of publication",RegexOptions.IgnoreCase) ||
        !ids.Add(id))continue;
      int Score(string sentence)=>terms.Count(t=>Regex.IsMatch(sentence,@"\b"+Regex.Escape(t)+@"\b",RegexOptions.IgnoreCase));
      if(Score(excerpt)!=terms.Length)continue;
      var line=Regex.Split(excerpt,@"(?<=[.!?])\s+").Where(s=>s.Length is >=25 and <=420 && Drafts.Allowed(s) && Score(s)>0)
        .OrderByDescending(Score).FirstOrDefault();
      if(line==null)continue;
      positive|=Regex.IsMatch(line,@"\b(increased|higher|positive association)\b",RegexOptions.IgnoreCase);
      negative|=Regex.IsMatch(line,@"\b(decreased|lower|negative association)\b",RegexOptions.IgnoreCase);
      sources.Add($"{title} ({date:yyyy-MM-dd})\n„{line}“\nhttps://europepmc.org/article/MED/{id}");
      if(sources.Count==3)break;
    }
    if(sources.Count==0)throw new InvalidOperationException();
    var hint=positive && negative?"Gegenläufige Begriffe gefunden. Messgrößen und Gruppen vergleichen.":
      "Ausschnitte aus Abstracts. Aussage und Kontext im Original prüfen.";
    return new("Fundstellen",TaskKind.Notes,$"Europe PMC · {string.Join(" ",terms)} · Abruf {today:yyyy-MM-dd}\n{hint}\n\n"+
      string.Join("\n\n",sources));
  }
}
