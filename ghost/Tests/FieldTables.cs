using GhostCursor;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

// Timing is deterministic. A second writer intervenes inside the focus
// callback between two actual COM writes to a new test document.
internal static class FieldTables
{
  [DllImport("user32.dll")] private static extern uint GetClipboardSequenceNumber();
  private static readonly Selection Data=Selection.Read(new object[,]{
    {"Testpark","2024 · MWh","2025 · MWh"},{"Nord",30d,44d},{"Süd",52d,48d},{"West",17d,20d}},"A1:C4")!;
  private const string Own="Meine Ergänzung";
  private static int failed;
  private static void Check(bool ok,string title)
  {
    Console.WriteLine((ok?"OK ":"FAIL ")+title);
    if(!ok)failed++;
  }

  private static bool Apply(OfficeWindow window,Func<bool> step)
  {
    var target=window.Target()??throw new InvalidOperationException("Testziel fehlt");
    try
    {
      Writer.ApplyData(target,Data,Idea.Table,()=>OfficeWindow.GetForegroundWindow()==window.Handle && step(),
        new Design(Look.Editorial));
      return true;
    }
    catch(InvalidOperationException) { return false; }
  }

  internal static int Run(string directory)
  {
    string root=Path.GetFullPath(directory);
    if(Directory.Exists(root) || File.Exists(root) || root.StartsWith(@"\\") ||
      Process.GetProcessesByName("WINWORD").Length>0 || Process.GetProcessesByName("POWERPNT").Length>0)
      throw new InvalidOperationException("Freie Office-Instanzen und neuer lokaler Ordner erforderlich");
    Directory.CreateDirectory(root);
    dynamic word=Activator.CreateInstance(Type.GetTypeFromProgID("Word.Application",true)!)!;
    if((int)word.Documents.Count!=0)throw new Exception("Word belegt");
    try
    {
      foreach(string scenario in new[]{"Normal","Wechsel","Konflikt","Abbruch"})
      {
        string path=Path.Combine(root,"Word-"+scenario+".docx");
        dynamic doc=word.Documents.Add();
        try
        {
          word.Visible=true;
          var window=OfficeWindow.Inspect((nint)(int)doc.ActiveWindow.Hwnd)!;
          FieldEnergy.Front(window);
          int calls=0;
          bool intervened=false;
          bool Before()
          {
            if(scenario=="Wechsel" && ++calls==2)
            {
              doc.Range(0,0).InsertAfter(Own);
              doc.Range(0,Own.Length).Select();
              intervened=true;
            }
            if(!intervened && scenario is "Konflikt" or "Abbruch" && (int)doc.Tables.Count==1 &&
              ((string)doc.Tables[1].Cell(1,1).Range.Text).StartsWith("Testpark"))
            {
              intervened=true;
              if(scenario=="Abbruch")return false;
              doc.Tables[1].Cell(2,1).Range.Text=Own;
            }
            return true;
          }
          uint clipboard=GetClipboardSequenceNumber();
          bool ok=Apply(window,Before);
          Check(OfficeWindow.GetForegroundWindow()==window.Handle && clipboard==GetClipboardSequenceNumber(),
            "Word behält Fokus und Zwischenablage · "+scenario);
          doc.SaveAs2(path,16);
          doc.Close(0);
          doc=word.Documents.Open(path,false,true);
          string Cell(int i,int j)=>(string)doc.Tables[1].Cell(i,j).Range.Text;
          bool one=(int)doc.Tables.Count==1;
          Check(scenario switch {
            "Normal"=>ok && one && Cell(1,1)=="Testpark\r\a" && Cell(4,3)=="20\r\a",
            "Wechsel"=>!ok && intervened && (int)doc.Tables.Count==0 && (string)doc.Content.Text==Own+"\r",
            "Konflikt"=>!ok && intervened && one && Cell(2,1)==Own+"\r\a" && Cell(2,2)=="\r\a",
            _=>!ok && intervened && (!one || Cell(2,1)=="\r\a")
          },"Word nach erneutem Öffnen · "+scenario);
        }
        finally { doc.Close(0); }
      }
    }
    finally { if((int)word.Documents.Count==0)word.Quit(0); }
    if(Process.GetProcessesByName("POWERPNT").Length!=0)throw new Exception("PowerPoint belegt");
    dynamic ppt=Activator.CreateInstance(Type.GetTypeFromProgID("PowerPoint.Application",true)!)!;
    if((int)ppt.Presentations.Count!=0)throw new Exception("PowerPoint belegt");
    try
    {
      foreach(string scenario in new[]{"Normal","Leer","Konflikt","Abbruch","Übernahme"})
      {
        string path=Path.Combine(root,"Folien-"+scenario+".pptx");
        dynamic deck=ppt.Presentations.Add(-1);
        try
        {
          bool blank=scenario=="Leer";
          int index=blank?1:2;
          dynamic first=deck.Slides.Add(1,12);
          if(!blank)first.Shapes.AddTextbox(1,50,50,200,40).TextFrame.TextRange.Text="Messung";
          deck.Windows[1].View.GotoSlide(1);
          var window=OfficeWindow.Inspect(Process.GetProcessesByName("POWERPNT").Single().MainWindowHandle)!;
          FieldEnergy.Front(window);
          bool intervened=false;
          bool Before()
          {
            if(!intervened && !blank && scenario!="Normal" && (int)deck.Slides.Count==2 &&
              (int)deck.Slides[2].Shapes.Count==1)
            {
              dynamic slide=deck.Slides[2];
              if((string)slide.Shapes[1].Table.Cell(1,1).Shape.TextFrame.TextRange.Text!="Testpark")return true;
              intervened=true;
              if(scenario=="Abbruch")return false;
              if(scenario=="Übernahme")
              {
                deck.Windows[1].View.GotoSlide(2);
                slide.Shapes.AddTextbox(1,10,10,200,40).TextFrame.TextRange.Text=Own;
              }
              else slide.Shapes[1].Table.Cell(2,1).Shape.TextFrame.TextRange.Text=Own;
            }
            return true;
          }
          uint clipboard=GetClipboardSequenceNumber();
          bool ok=Apply(window,Before);
          Check(OfficeWindow.GetForegroundWindow()==window.Handle && clipboard==GetClipboardSequenceNumber(),
            "PowerPoint behält Fokus und Zwischenablage · "+scenario);
          deck.SaveAs(path,24);
          deck.Close();
          deck=ppt.Presentations.Open(path,-1,0,0);
          bool one=(int)deck.Slides.Count==index && (int)deck.Slides[index].Shapes.Count>=1;
          string Cell(int i,int j)=>(string)deck.Slides[index].Shapes[1].Table.Cell(i,j).Shape.TextFrame.TextRange.Text;
          Check(scenario switch {
            "Normal" or "Leer"=>ok && one && Cell(1,1)=="Testpark" && Cell(4,3)=="20",
            "Konflikt"=>!ok && intervened && one && Cell(2,1)==Own && Cell(2,2)=="",
            "Übernahme"=>!ok && intervened && one && Cell(2,1)=="" && (int)deck.Slides[2].Shapes.Count==2 &&
              (string)deck.Slides[2].Shapes[2].TextFrame.TextRange.Text==Own,
            _=>!ok && intervened && (!one || Cell(2,1)=="")
          },"PowerPoint nach erneutem Öffnen · "+scenario);
        }
        finally { deck.Saved=-1;deck.Close(); }
      }
    }
    finally { if((int)ppt.Presentations.Count==0)ppt.Quit(); }
    return failed==0?0:2;
  }
}
