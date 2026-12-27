using System.IO;
using System.Text;

namespace GhostCursor;

// Example adapter for editors that accept plain UTF-8 files. Never execute
// content, invoke a file association, or write into an active editor buffer.
internal sealed class EditorFile : ITextTarget
{
  private readonly string path;
  public string Label=>"Neue Textdatei · "+path;
  public string Action=>"Textdatei anlegen";
  internal EditorFile(string destination)
  {
    path=Path.GetFullPath(destination);
    if(!Path.GetExtension(path).Equals(".txt",StringComparison.OrdinalIgnoreCase) ||
       path.StartsWith(@"\\") || path[2..].Contains(':') || File.Exists(path) || Directory.Exists(path))
      throw new InvalidOperationException();
  }
  public void Insert(string body,Func<bool> valid)
  {
    if(!Drafts.Allowed(body) || !valid())throw new InvalidOperationException();
    string temporary=Path.Combine(Path.GetDirectoryName(path)!,Path.GetRandomFileName());
    var file=new FileStream(temporary,FileMode.CreateNew,FileAccess.Write,FileShare.None);
    try
    {
      using(file)file.Write(new UTF8Encoding(false,true).GetBytes(body));
      if(!valid())throw new InvalidOperationException();
      File.Move(temporary,path,false);
    }
    catch
    {
      File.Delete(temporary);
      throw;
    }
  }
}
