using System.IO;
using System.Text.Json;

namespace GhostCursor;

internal enum Look { Native, Editorial, Studio }

// Typed preferences only. No arbitrary prompt, font path, template or document content.
internal sealed record Design(Look Look = Look.Native, int Points = 5, bool Formal = false)
{
  internal static readonly Design Default = new();
  internal static string? FileFor(int slot,string? key = null) =>
    Preferences.Scoped(slot,key) is string path ? path + ".design" : null;

  internal static Design? Parse(string text,Design current)
  {
    if (text.Length is 0 or > 2048) return null;
    string? Match(string pattern)
    {
      var values = System.Text.RegularExpressions.Regex.Matches(text.ToLowerInvariant(),pattern)
        .Select(m => m.Groups[1].Value).Distinct().Take(2).ToArray();
      return values.Length == 1 ? values[0] : null;
    }
    var look = Match(@"\b(?:stil|style|look)\s*[:=]\s*(editorial|studio|office)\b");
    var points = Match(@"\b(?:max(?:imum)?\.?|maximal|höchstens|at most|up to|bis zu)\s*([345])\s*(?:bullet(?: points)?s?|kernaussagen|punkte|stichpunkte)\b");
    var tone = Match(@"\b(?:ton|tone|anrede)\s*[:=]\s*(förmlich|formal|sie|persönlich|informal|du)\b");
    if (look == null && points == null && tone == null) return null;
    return new(look switch { "editorial" => Look.Editorial, "studio" => Look.Studio, "office" => Look.Native, _ => current.Look },
      points == null ? current.Points : int.Parse(points), tone == null ? current.Formal : tone is "förmlich" or "formal" or "sie");
  }
  internal string Name => Look switch { Look.Editorial => "Editorial", Look.Studio => "Studio", _ => "Office" };
  internal int[] Palette => Look switch
  {
    Look.Editorial => [0x584C12, 0x285CC8, 0x985446, 0x254979, 0x846176],
    Look.Studio => [0xBA303F, 0x837500, 0x2F53C6, 0x8138A4, 0x627441],
    _ => [0x836312, 0x337FEE, 0x966B59, 0x4F599A, 0x826770]
  };
  internal string Accent => Look switch { Look.Editorial => "#124C58", Look.Studio => "#3F30BA", _ => "#126383" };
  internal string Font => Look == Look.Editorial ? "Georgia" : "Aptos";
  internal string Greet => Formal ? "Guten Tag," : "Hallo,";
  internal string Sign => Formal ? "Mit freundlichen Grüßen" : "Viele Grüße";
  internal string Mail(string points) => $"{Greet}\n\n{points}\n\n" +
    (Formal ? "Haben Sie dazu Ergänzungen?" : "Gibt es dazu noch Ergänzungen?") + $"\n\n{Sign}";

  internal static Design Load(string? path)=>Load(path,out _);

  internal static Design Load(string? path,out ProfileFile? stored)
  {
    stored=null;
    try
    {
      if(path==null)return Default;
      stored=new ProfileFile(path,512);
      if (stored.Data!=null && JsonSerializer.Deserialize<Design>(stored.Data) is { Points: >= 3 and <= 5 } d &&
          Enum.IsDefined(d.Look)) return d;
    }
    catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException) { }
    return Default;
  }

  internal bool Save(string? path)
  {
    Load(path,out var stored);
    return SaveTo(stored);
  }

  internal bool SaveTo(ProfileFile? stored)
  {
    if(stored==null || !Enum.IsDefined(Look) || Points is < 3 or > 5)return false;
    try
    {
      stored.Save(this==Default?null:JsonSerializer.SerializeToUtf8Bytes(this));
      return true;
    }
    catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
  }
}
