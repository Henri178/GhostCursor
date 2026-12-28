using System.Net;
using System.Net.Http;
using System.Runtime.CompilerServices;

namespace GhostCursor;

// Only fixed messages may reach a job or a log. The request URI contains
// the words that were typed, and servers can return arbitrary diagnostics.
internal sealed class LiteratureIssue(string message):InvalidOperationException(message);

internal static class LiteratureAccess
{
  private sealed class Pace
  {
    private readonly SemaphoreSlim gate=new(1,1);
    private long next,hold;
    internal void Pause(TimeSpan duration)=>Interlocked.Exchange(ref hold,
      Environment.TickCount64+(long)Math.Clamp(duration.TotalMilliseconds,1000,86_400_000));

    internal async Task<HttpResponseMessage> Start(HttpClient client,string url,string service,CancellationToken cancel)
    {
      await gate.WaitAsync(cancel).ConfigureAwait(false);
      Task<HttpResponseMessage> pending;
      try
      {
        long wait=next-Environment.TickCount64;
        if(wait>0)await Task.Delay(TimeSpan.FromMilliseconds(wait),cancel).ConfigureAwait(false);
        cancel.ThrowIfCancellationRequested();
        if(Interlocked.Read(ref hold)>Environment.TickCount64)throw Later(service);
        pending=client.GetAsync(url,cancel);
        // Space request starts, including retries, across the four jobs.
        next=Environment.TickCount64+400;
      }
      finally { gate.Release(); }
      return await pending.ConfigureAwait(false);
    }
  }

  private sealed class Services
  {
    internal readonly Pace Index=new(),Records=new();
  }
  private static readonly ConditionalWeakTable<HttpClient,Services> Limits=new();
  private static LiteratureIssue Later(string service)=>new($"{service} · Bitte später erneut versuchen");

  internal static async Task<byte[]> Read(HttpClient client,string url,bool pubmed,CancellationToken cancel)
  {
    string service=pubmed?"PubMed":"Europe PMC";
    var limits=Limits.GetOrCreateValue(client);
    var pace=pubmed?limits.Records:limits.Index;
    for(int attempt=0;;attempt++)
    {
      try
      {
        using var response=await pace.Start(client,url,service,cancel).ConfigureAwait(false);
        cancel.ThrowIfCancellationRequested();
        if(response.StatusCode==HttpStatusCode.OK)
        {
          byte[] bytes=await response.Content.ReadAsByteArrayAsync(cancel).ConfigureAwait(false);
          cancel.ThrowIfCancellationRequested();
          return bytes;
        }
        if(response.StatusCode==HttpStatusCode.TooManyRequests || response.Headers.RetryAfter!=null)
        {
          var retry=response.Headers.RetryAfter;
          pace.Pause(retry?.Delta ?? (retry?.Date-DateTimeOffset.UtcNow) ?? TimeSpan.FromSeconds(30));
          throw Later(service);
        }
        if(attempt!=0 || (int)response.StatusCode is not (408 or 500 or 502 or 503 or 504))
          throw new LiteratureIssue($"{service} · Abruf fehlgeschlagen (HTTP {(int)response.StatusCode})");
      }
      catch(OperationCanceledException) when(!cancel.IsCancellationRequested)
      {
        if(attempt!=0)throw new LiteratureIssue($"{service} · Zeit überschritten");
      }
      catch(HttpRequestException ex)
      {
        cancel.ThrowIfCancellationRequested();
        if(attempt!=0 || ex.HttpRequestError is not (HttpRequestError.ConnectionError or
          HttpRequestError.NameResolutionError or HttpRequestError.ResponseEnded))
          throw new LiteratureIssue($"{service} · Verbindung oder Antwort prüfen");
      }
      // Only a failed read is retried. Never repeat the other service,
      // send another query, or use another endpoint.
      await Task.Delay(900,cancel).ConfigureAwait(false);
    }
  }
}
