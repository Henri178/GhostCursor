using System.IO;
using System.Text.Json;

namespace GhostCursor;

// Only integer enum IDs and bounded counters cross the session boundary.
// Score both the last transition and its previous step (back off on sparse data).
internal sealed class Preferences
{
  internal static string Location => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
    "GhostCursor", "choices-v1.json");
  private readonly string? path;
  private readonly bool enabled;
  private readonly Dictionary<Key, Count> counts = [];
  private readonly record struct Key(Tool Source, Tool? Via, Tool Target, TaskKind Kind, Topic Topic = Topic.General);
  private record Count(Key Path, int Yes, int No);
  internal bool StorageError { get; private set; }

  internal Preferences(string? path = null,bool enabled=true)
  {
    this.enabled=enabled;
    if(!enabled)return;
    this.path = path;
    if (path == null) return;
    try
    {
      if (!File.Exists(path)) return;
      if (new FileInfo(path).Length > 262144) throw new InvalidDataException();
      var saved = JsonSerializer.Deserialize<Count[]>(File.ReadAllBytes(path)) ?? [];
      foreach (var c in saved.Take(1024))
        if (c != null && Enum.IsDefined(c.Path.Source) && Enum.IsDefined(c.Path.Target) &&
            (!c.Path.Via.HasValue || Enum.IsDefined(c.Path.Via.Value)) && Enum.IsDefined(c.Path.Kind) && Enum.IsDefined(c.Path.Topic) &&
            c.Yes is >= 0 and <= 100 && c.No is >= 0 and <= 100) counts[c.Path] = c;
    }
    catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
    { StorageError = true; }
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
    if(!enabled)return;
    foreach (var key in Keys(route, kind, topic))
    {
      var c = counts.GetValueOrDefault(key) ?? new(key, 0, 0);
      if (c.Yes + c.No >= 90) c = new(key, c.Yes / 2, c.No / 2);
      if (counts.Count >= 1024 && !counts.ContainsKey(key)) counts.Remove(counts.Keys.First());
      counts[key] = new(key, c.Yes + (accepted ? 1 : 0), c.No + (accepted ? 0 : 1));
    }
    if (path == null || StorageError) return;
    try
    {
      Directory.CreateDirectory(Path.GetDirectoryName(path)!);
      var temp = path + ".tmp";
      File.WriteAllBytes(temp, JsonSerializer.SerializeToUtf8Bytes(counts.Values));
      File.Move(temp, path, true);
    }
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
    1 => Location + ".project1",
    2 => Location + ".project2",
    _ => Location
  };

  internal static string? Scoped(int slot, string? key)
  {
    if (key == null) return Project(slot); // Windows-local, no ChatGPT connection
    if (key.Length != 64 || !key.All(char.IsAsciiHexDigit)) return null;
    return Project(slot) + "." + key.ToLowerInvariant();
  }

  internal static bool Reset(int slot = 0, string? key = null)
  {
    if (Scoped(slot,key) is not string path) return false;
    try { File.Delete(path); File.Delete(path + ".tmp"); return true; }
    catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
  }
}
