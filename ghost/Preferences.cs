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
  private readonly Dictionary<Key, Count> counts = [];
  private readonly record struct Key(Tool Source, Tool? Via, Tool Target, TaskKind Kind, Topic Topic = Topic.General);
  private record Count(Key Path, int Yes, int No);
  internal bool StorageError { get; private set; }

  internal Preferences(string? path = null)
  {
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
    catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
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

  internal Tool? Next(Tool from, Draft[] available, Topic topic = Topic.General)
  {
    var eligible = counts.Values.Where(c => c.Path.Source == from && c.Path.Target != from &&
        c.Path.Via == null && available.Any(a => a.Kind == c.Path.Kind)).ToArray();
    var specific = eligible.Where(c => c.Path.Topic == topic).ToArray();
    var candidates = (specific.Length > 0 ? specific : eligible.Where(c => c.Path.Topic == Topic.General))
      .GroupBy(c => c.Path.Target)
      .Select(g => (target: g.Key, support: g.Sum(c => c.Yes - c.No)))
      .OrderByDescending(x => x.support).ToArray();
    if (candidates.Length == 0 || candidates[0].support < 2 ||
      candidates.Length > 1 && candidates[0].support == candidates[1].support) return null;
    return candidates[0].target;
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
