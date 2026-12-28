using System.IO;

namespace GhostCursor;

// A settings window and an observer can hold separate revisions. Replace only
// the bytes that the caller saw. A deleted file must not be silently recreated.
internal sealed class ProfileFile
{
  private static readonly object gate=new();
  private readonly string path;
  private readonly int limit;
  internal byte[]? Data {get;private set;}

  internal ProfileFile(string path,int limit)
  {
    this.path=Path.GetFullPath(path);
    this.limit=limit;
    Data=Read();
  }

  private byte[]? Read()
  {
    try
    {
      if((File.GetAttributes(path) & (FileAttributes.Directory|FileAttributes.ReparsePoint))!=0)
        throw new IOException("Ungültige Profildatei.");
      using var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read);
      if(stream.Length>limit)throw new IOException("Profil zu groß.");
      var data=new byte[(int)stream.Length];
      stream.ReadExactly(data);
      return data;
    }
    catch(FileNotFoundException){return null;}
    catch(DirectoryNotFoundException){return null;}
  }

  private void Check()
  {
    var current=Read();
    if(current==null ? Data!=null : Data==null || !current.AsSpan().SequenceEqual(Data))
      throw new IOException("Profil zwischenzeitlich geändert.");
  }

  internal void Save(byte[]? next)
  {
    lock(gate)
    {
      if(next==null)
      {
        Check();
        if(Data!=null)File.Delete(path);
        Data=null;
        return;
      }
      if(next.Length>limit)throw new IOException("Profil zu groß.");
      var folder=Path.GetDirectoryName(path)!;
      Directory.CreateDirectory(folder);
      var temp=Path.Combine(folder,Path.GetRandomFileName());
      bool created=false;
      try
      {
        using(var file=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
        {
          created=true;
          file.Write(next);
          file.Flush(true);
        }
        Check();
        if(Data==null)File.Move(temp,path);
        else File.Replace(temp,path,null);
        created=false;
        Data=next;
      }
      finally {if(created)File.Delete(temp);}
    }
  }
}
