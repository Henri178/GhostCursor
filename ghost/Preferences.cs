using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GhostCursor;

// Only integer enum IDs and bounded counters cross the session boundary.
// Score both the last transition and its previous step (back off on sparse data).
internal sealed class Preferences
{
  internal static string Location => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
    "GhostCursor", "choices-v1.json");
  private readonly ProfileFile? file;
  internal bool Enabled {get;private set;}
  private readonly Dictionary<Key, Count> counts = [];
  private readonly record struct Key([property:JsonRequired] Tool Source, Tool? Via, [property:JsonRequired] Tool Target,
    [property:JsonRequired] TaskKind Kind, Topic Topic = Topic.General);
  private record Count([property:JsonRequired] Key Path,[property:JsonRequired] int Yes,[property:JsonRequired] int No);
  private static readonly JsonSerializerOptions format=new()
    { AllowDuplicateProperties=false, UnmappedMemberHandling=JsonUnmappedMemberHandling.Disallow };
  internal bool StorageError { get; private set; }
  internal bool HasFile=>file?.Data!=null;

  // The same decision may also have an intermediate app and a topic-specific
  // counter. Show only its base weight, never a sum over all four variants.
  internal IEnumerable<(TaskKind Kind,int Yes,int No)> Summary()=>
    counts.Values.Where(c=>c.Path.Via==null && c.Path.Topic==Topic.General)
      .GroupBy(c=>c.Path.Kind).Select(g=>(Kind:g.Key,Yes:g.Sum(c=>c.Yes),No:g.Sum(c=>c.No)))
      .OrderByDescending(x=>x.Yes+x.No).ThenBy(x=>x.Kind);

  internal Preferences(string? path = null,bool enabled=true)
  {
    Enabled=enabled;
    if (!enabled || path==null) return;
    try
    {
      file=new ProfileFile(path,262144);
      if(file.Data==null)return;
      var saved=JsonSerializer.Deserialize<Count[]>(file.Data,format);
      if(saved==null || saved.Length>1024)throw new InvalidDataException();
      foreach (var c in saved)
        if (c==null || !Enum.IsDefined(c.Path.Source) || !Enum.IsDefined(c.Path.Target) ||
            (c.Path.Via.HasValue && !Enum.IsDefined(c.Path.Via.Value)) || !Enum.IsDefined(c.Path.Kind) ||
            !Enum.IsDefined(c.Path.Topic) || c.Yes is < 0 or > 100 || c.No is < 0 or > 100 ||
            !counts.TryAdd(c.Path,c))throw new InvalidDataException();
    }
    catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
    { counts.Clear(); StorageError = true; }
  }

  private static IEnumerable<Key> Keys(IReadOnlyList<Tool> route, TaskKind kind, Topic topic)
  {
    yield return new(route[0], null, route[^1], kind);
    if (route.Count > 2) yield return new(route[0], route[^2], route[^1], kind);
    if (topic != Topic.General)
    {
      yield return new(route[0], null, route[^1], kind, topic);
      if (route.Count > 2) yield return new(route[0], route[^2], route[^1], kind, topic);
    }
  }

  internal void Learn(IReadOnlyList<Tool> route, TaskKind kind, bool accepted, Topic topic = Topic.General)
  {
    if(!Enabled)return;
    foreach (var key in Keys(route, kind, topic))
    {
      var c = counts.GetValueOrDefault(key) ?? new(key, 0, 0);
      if (c.Yes + c.No >= 90) c = new(key, c.Yes / 2, c.No / 2);
      if (counts.Count >= 1024 && !counts.ContainsKey(key)) counts.Remove(counts.Keys.First());
      counts[key] = new(key, c.Yes + (accepted ? 1 : 0), c.No + (accepted ? 0 : 1));
    }
    if (file == null || StorageError) return;
    try { file.Save(JsonSerializer.SerializeToUtf8Bytes(counts.Values,format)); }
    catch (Exception e) when (e is IOException or UnauthorizedAccessException) { StorageError = true; }
  }

  internal double Bonus(IReadOnlyList<Tool> route, TaskKind kind, Topic topic = Topic.General)
  {
    double total = 0;
    foreach (var key in Keys(route, kind, topic))
      if (counts.TryGetValue(key, out var c))
        total += (key.Topic == Topic.General && topic != Topic.General ? 0.6 : 1) * (key.Via == null ? 3 : 2) * Math.Log((c.Yes + 2d) / (c.No + 2d));
    return Math.Clamp(total, -8, 8);
  }

  internal bool Avoid(IReadOnlyList<Tool> route,TaskKind kind,Topic topic)
  {
    var key = Keys(route,kind,topic).Last();
    return counts.TryGetValue(key,out var c) && c.No >= 3 && c.No >= 3 * (c.Yes + 1);
  }

  internal TaskKind? PreferredOutput(Tool source,Topic topic=Topic.General)
  {
    var top=counts.Values.Where(c=>c.Path.Source==source && c.Path.Target==Tool.ParallelOutput && c.Path.Topic==topic && c.Yes>=2)
      .OrderByDescending(c=>c.Yes).Take(2).ToArray();
    return top.Length==0 || top.Length==2 && top[0].Yes==top[1].Yes?null:top[0].Path.Kind;
  }

  internal static Topic Shape(Selection x) => (x.Temporal,x.Series > 1) switch
  {
    (true,true)=>Topic.MultiTimeSeries, (true,false)=>Topic.TimeSeries,
    (false,true)=>Topic.MultiCategories, _=>Topic.Categories
  };
  internal static TaskKind ChartKind(Idea i) => i switch
  {
    Idea.Bar=>TaskKind.ChartBar, Idea.Line=>TaskKind.ChartLine,
    Idea.Column=>TaskKind.ChartColumn, Idea.Table=>TaskKind.ChartTable,
    _=>throw new ArgumentOutOfRangeException(nameof(i))
  };
  internal void ChartChoice(Selection data, Idea idea, bool accepted)
  {
    if (!data.Prose && idea != Idea.Points)
      Learn([Tool.Excel,Tool.Slides],ChartKind(idea),accepted,Shape(data));
  }
  internal Idea[] Order(Selection data,Idea[] eligible)
  {
    if (data.Prose || eligible.Length < 2) return eligible;
    int Votes(Idea idea) => counts.TryGetValue(new(Tool.Excel,null,Tool.Slides,ChartKind(idea),Shape(data)),out var c)
      ? c.Yes-c.No : 0;
    var ranked = eligible.OrderByDescending(Votes).ToArray();
    return Votes(ranked[0]) >= 2 && Votes(ranked[0]) > Votes(ranked[1]) ? ranked : eligible;
  }

  internal Tool? Next(Tool from, Draft[] available, Topic topic = Topic.General)
    => NextKind(from,available.Select(d=>d.Kind).ToArray(),topic);

  internal Tool? NextKind(Tool from, IReadOnlyCollection<TaskKind> available, Topic topic)
    => Forecast([from],available,topic).Cast<Tool?>().FirstOrDefault();

  // Only rank destinations for which we have an eligible draft. Prefer the
  // observed intermediate application when the route has enough evidence.
  internal Tool[] Forecast(IReadOnlyList<Tool> route, IReadOnlyCollection<TaskKind> available, Topic topic)
  {
    var eligible = counts.Values.Where(c => c.Path.Source == route[0] && c.Path.Target!=Tool.ParallelOutput && !route.Contains(c.Path.Target) &&
        available.Contains(c.Path.Kind)).ToArray();
    var specific = eligible.Where(c => c.Path.Topic == topic).ToArray();
    var relevant = specific.Length > 0 ? specific : eligible.Where(c => c.Path.Topic == Topic.General).ToArray();
    var via = route.Count > 1 ? relevant.Where(c => c.Path.Via == route[^1]).ToArray() : [];
    var candidates = (via.Length > 0 ? via : relevant.Where(c => c.Path.Via == null))
      .GroupBy(c => c.Path.Target)
      .Select(g => (target: g.Key, support: g.Sum(c => c.Yes - c.No)))
      .Where(x => x.support >= 2).OrderByDescending(x => x.support).ToArray();
    if (candidates.Length > 1 && candidates[0].support == candidates[1].support) return [];
    return candidates.Take(2).Select(x=>x.target).ToArray();
  }

  internal static string Project(int slot) => slot switch
  {
    0 => Location,
    1 => Location + ".project1",
    2 => Location + ".project2",
    _ => throw new ArgumentOutOfRangeException(nameof(slot))
  };

  internal static string? Scoped(int slot, string? key)
  {
    if(slot is < 0 or > 2)return null;
    if (key == null) return Project(slot); // Windows-local, no ChatGPT connection
    if (key.Length != 64 || !key.All(char.IsAsciiHexDigit)) return null;
    return Project(slot) + "." + key.ToLowerInvariant();
  }

  internal bool Reset()
  {
    if (file==null) return false;
    try
    {
      file.Save(null);
      counts.Clear();
      Enabled=false;
      return true;
    }
    catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
  }
}
