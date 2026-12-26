using GhostCursor;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Runtime.InteropServices;

internal static class FieldMail
{
  [DllImport("user32.dll")] private static extern uint GetClipboardSequenceNumber();
  [DllImport("user32.dll")] private static extern bool SetForegroundWindow(nint hwnd);

  // Runs only under scripts/ghost-practice.js. This process has no access to
  // provider settings. Its parent verifies the entire request before generation.
  internal static int Run(string directory)
  {
    Console.InputEncoding=new UTF8Encoding(false);
    Console.OutputEncoding=new UTF8Encoding(false);
    static void Send(object message)=>Console.WriteLine(JsonSerializer.Serialize(message));
    static JsonElement Receive(string kind)
    {
      string line=Console.ReadLine() ?? throw new EndOfStreamException();
      var m=JsonSerializer.Deserialize<JsonElement>(line);
      if(m.GetProperty("kind").GetString()!=kind) throw new InvalidOperationException("Unexpected host response");
      return m;
    }
    string PathFor(string file) => Path.Combine(directory,file);
    var hello=Receive("hello");
    int version=hello.GetProperty("version").GetInt32();
    var account=Receive("identity");
    if(!account.TryGetProperty("key",out var key)||key.GetString()?.Length!=64) throw new Exception("Sign-in required");
    Send(new {kind="state",version,enabled=true,analysis=false,useStyle=true});
    if(Process.GetProcessesByName("WINWORD").Any(p=>p.MainWindowHandle!=0))throw new Exception("Word is already open.");
    dynamic word=Activator.CreateInstance(Type.GetTypeFromProgID("Word.Application",true)!)!;
    dynamic? doc=null, file=null;
    try
    {
      if((int)word.Documents.Count!=0) throw new Exception("Word is in use");
      var brief=File.ReadAllText(PathFor("Projektbrief.txt")).Trim();
      doc=word.Documents.Add();
      doc.Content.Text=brief.ReplaceLineEndings("\r");
      doc.SaveAs2(PathFor("Projektbrief.docx"),16);
      word.Visible=true;
      doc.Activate();
      doc.Content.Select();
      var window=OfficeWindow.Inspect((nint)(int)word.ActiveWindow.Hwnd)??throw new Exception("No test window");
      if(window.App!="WINWORD" || (string)word.ActiveDocument.FullName!=PathFor("Projektbrief.docx"))
        throw new Exception("Wrong Word document");
      if(OfficeWindow.GetForegroundWindow()!=window.Handle)
      {
        SetForegroundWindow(window.Handle);
        if(!SpinWait.SpinUntil(()=>OfficeWindow.GetForegroundWindow()==window.Handle,500))
        {
          var element=System.Windows.Automation.AutomationElement.FromHandle(window.Handle);
          if(element.Current.ClassName!="OpusApp" || element.Current.ProcessId!=window.Pid)
            throw new Exception("Test document owner changed");
          element.SetFocus();
          doc.Content.Select();
        }
        if(!SpinWait.SpinUntil(()=>OfficeWindow.GetForegroundWindow()==window.Handle,5000))
          throw new Exception("Test document inactive");
      }
      var source=new Surface(window.Handle,window.Pid,window.Started,Tool.Word);
      var text=Foreground.Capture(source,window,false)??throw new Exception("Selection missing");
      if(text.Text.ReplaceLineEndings("\n")!=brief.ReplaceLineEndings("\n"))throw new Exception("Selection mismatch");
      var flow=new Flow(new(),design:new(Look.Editorial,3,false));
      flow.Observe(source,text);
      Thread.Sleep(925);
      flow.Observe(source,text);
      var plan=flow.Current ?? throw new Exception("No proposal");
      var snapshot=flow.Pin(plan,plan.Options[0]) ?? throw new Exception("Could not pin");
      var bundle=ParallelPlan.Prepare(snapshot,default);
      bundle.Follow(Tool.Mail);
      if(!bundle.CanAsk || bundle.Current.Kind!=TaskKind.Reply) throw new Exception("No mail draft");
      var local=bundle.Current;
      ParallelDocuments.SaveNew(PathFor("Mail-lokal.docx"),local,ParallelDocuments.Build(local,snapshot.Style,""));
      int id=bundle.Begin(1);
      var time=Stopwatch.StartNew();
      Send(new {kind="draft",version,id,parallel=true,task=bundle.Current.ModelTask.ToString(),
        text=snapshot.Sources.Single().Text,style=new {look="Editorial",points=3,formal=false}});
      // Simulate continuing the project in Word while the actual provider is running.
      string addition="Interne Abnahme durch das Projektteam. Den Entwurf vor dem Versand gemeinsam prüfen.";
      doc.Content.InsertAfter(addition);
      doc.Range((int)doc.Content.End-1-addition.Length,(int)doc.Content.End-1).Select();
      string selected=word.Selection.Text;
      if(!selected.Contains("Interne Abnahme")) throw new Exception("Concurrent Word edit missing");
      var before=OfficeWindow.GetForegroundWindow();
      uint sequence=GetClipboardSequenceNumber();
      bundle.Follow(Tool.Slides);
      var held=bundle.Current;
      var reply=Receive("result");
      if(reply.GetProperty("version").GetInt32()!=version || !reply.GetProperty("parallel").GetBoolean() ||
         !bundle.Resolve(reply.GetProperty("id").GetInt32(),reply.GetProperty("text").GetString()) ||
         bundle.Variant is not {} variant)throw new Exception("No model variant");
      bool focused=before==OfficeWindow.GetForegroundWindow() && before==window.Handle;
      bool sameClipboard=sequence==GetClipboardSequenceNumber();
      bool intact=selected==(string)word.Selection.Text && held==bundle.Current && ((string)doc.Content.Text).Contains(addition);
      if(variant.Body.Contains("Interne Abnahme"))throw new Exception("Unexpected local note in reply");
      var path=PathFor("Mail-ChatGPT.docx");
      ParallelDocuments.SaveNew(path,variant,ParallelDocuments.Build(variant,snapshot.Style,""));
      file=word.Documents.Open(path,false,true,false);
      bool identical=((string)file.Content.Text).ReplaceLineEndings("\n").Contains(variant.Body.ReplaceLineEndings("\n"));
      File.WriteAllText(PathFor("Ergebnis.txt"),variant.Body);
      File.WriteAllText(PathFor("Abnahme.json"),JsonSerializer.Serialize(new{elapsedMs=time.ElapsedMilliseconds,
        length=brief.Length,focused,sameClipboard,intact,identical,model=reply.GetProperty("model").GetString()}));
      if(!intact || !identical)throw new Exception("Output mismatch");
      return 0;
    }
    finally
    {
      if(file!=null)file.Close(0);
      if(doc!=null)doc.Close(0);
      if((int)word.Documents.Count==0)word.Quit();
    }
  }
}
