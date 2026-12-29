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
    path=NewLocalFile.Check(destination,".txt");
  }
  public void Insert(string body,Func<bool> valid)
  {
    if(!Drafts.Allowed(body))throw new InvalidOperationException();
    NewLocalFile.Write(path,new UTF8Encoding(false,true).GetBytes(body),valid);
  }
}

// An offline mail draft. No recipient, HTML, external references, attachments,
// shell invocation, Outlook account access or transport. User text is body only.
internal sealed class DraftFile : ITextTarget
{
  private readonly string path;
  public string Label=>"Neue Maildatei ohne Empfänger · "+path;
  public string Action=>"Entwurf speichern";
  internal DraftFile(string destination)=>path=NewLocalFile.Check(destination,".eml");
  public void Insert(string body,Func<bool> valid)
  {
    if(!Drafts.Allowed(body) || string.IsNullOrWhiteSpace(body))throw new InvalidOperationException();
    const string headers="X-Unsent: 1\r\nMIME-Version: 1.0\r\nContent-Type: text/plain; charset=utf-8\r\n"+
      "Content-Transfer-Encoding: base64\r\n\r\n";
    var bytes=new UTF8Encoding(false,true).GetBytes(body.ReplaceLineEndings("\r\n"));
    var mail=headers+Convert.ToBase64String(bytes,Base64FormattingOptions.InsertLineBreaks)+"\r\n";
    NewLocalFile.Write(path,Encoding.ASCII.GetBytes(mail),valid);
  }
}

internal static class DraftExport
{
  internal static void Save(string path,Draft draft,bool calendar,Func<bool> valid)
  {
    string destination=NewLocalFile.Check(path,calendar?".ics":".txt");
    string text=draft switch
    {
      { Kind:TaskKind.Calendar,Meeting:{} slot } when calendar=>slot.Ics(),
      { Kind:TaskKind.Render or TaskKind.Layers,Manifest:{Length:>0} list } when !calendar=>list,
      _=>throw new InvalidOperationException()
    };
    NewLocalFile.Write(destination,new UTF8Encoding(false,true).GetBytes(text),
      ()=>valid() && (!calendar || draft.Meeting!.Start>DateTime.Now));
  }
}

internal static class NewLocalFile
{
  internal static string Check(string destination,string extension)
  {
    string path=Path.GetFullPath(destination);
    if(!Path.GetExtension(path).Equals(extension,StringComparison.OrdinalIgnoreCase) ||
       path.StartsWith(@"\\") || path[2..].Contains(':') || File.Exists(path) || Directory.Exists(path))
      throw new InvalidOperationException();
    return path;
  }

  internal static void Write(string path,byte[] content,Func<bool> valid)
  {
    if(!valid())throw new InvalidOperationException();
    string temporary=Path.Combine(Path.GetDirectoryName(path)!,Path.GetRandomFileName());
    var file=new FileStream(temporary,FileMode.CreateNew,FileAccess.Write,FileShare.None);
    try
    {
      using(file)file.Write(content);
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
