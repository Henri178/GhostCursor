using GhostCursor;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Automation;

// A fresh Edge profile and a disposable local form. Never attach to a
// previously open browser, type keys, submit, or follow a network link.
internal static class FieldEdge
{
  [DllImport("user32.dll")] private static extern uint GetClipboardSequenceNumber();
  internal static int Run(string directory)
  {
    if(Directory.Exists(directory))throw new IOException();
    var folder=Directory.CreateDirectory(directory).FullName;
    var nonce="GhostCursor-"+Guid.NewGuid().ToString("N");
    var file=Path.Combine(folder,"form.html");
    File.WriteAllText(file,$$"""
      <!doctype html><meta charset="utf-8"><title>{{nonce}}</title>
      <meta http-equiv="Content-Security-Policy" content="default-src 'none'; form-action 'none'">
      <h1>Testpark</h1>
      <form><fieldset><legend>Jahresvergleich</legend>
      <label>Notizen <textarea rows="7" cols="52" autofocus></textarea></label>
      <label>Eigene Eingabe <textarea>Offene Frage</textarea></label>
      </fieldset></form>
      """);
    string edge=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
      "Microsoft","Edge","Application","msedge.exe");
    var start=new ProcessStartInfo(edge){UseShellExecute=false,RedirectStandardError=true,RedirectStandardOutput=true};
    foreach(var flag in new[]{"--user-data-dir="+Path.Combine(folder,"profile"),"--no-first-run",
      "--disable-sync","--disable-extensions","--disable-background-networking","--disable-default-apps",
      "--disable-features=msEdgeFirstRunExperience","--no-default-browser-check",
      "--force-renderer-accessibility","--app="+new Uri(file).AbsoluteUri})
      start.ArgumentList.Add(flag);
    using var browser=Process.Start(start)!;
    browser.BeginErrorReadLine();
    browser.BeginOutputReadLine();
    bool TestWindow()
    {
      browser.Refresh();
      return !browser.HasExited && browser.MainWindowHandle!=0 &&
        browser.MainWindowTitle.Contains(nonce,StringComparison.Ordinal);
    }
    void Check(bool success,string label)
    {
      Console.WriteLine((success?"OK ":"FAIL ")+label);
      if(!success)throw new Exception(label);
    }
    try
    {
      Check(SpinWait.SpinUntil(TestWindow,25000),"Eigenes lokales Edge-Fenster");
      var handle=browser.MainWindowHandle;
      // Wait out browser startup before acquiring a target or claiming it.
      Thread.Sleep(3200);
      var active=Foreground.Inspect(handle,null,0)!;
      if(active.Tool==Tool.Browser && active.Pid==browser.Id && TestWindow() && browser.MainWindowHandle==handle &&
         OfficeWindow.GetForegroundWindow()!=handle)
      {
        var owned=AutomationElement.FromHandle(handle);
        if(owned.Current.ProcessId!=browser.Id || !owned.Current.Name.Contains(nonce))throw new Exception("Test window changed");
        owned.SetFocus();
        SpinWait.SpinUntil(()=>OfficeWindow.GetForegroundWindow()==handle,4000);
      }
      Console.WriteLine($"Browser identity {active.Tool==Tool.Browser && active.Pid==browser.Id}, test window {TestWindow()}, same handle {browser.MainWindowHandle==handle}");
      Check(active.Tool==Tool.Browser && active.Pid==browser.Id &&
        OfficeWindow.GetForegroundWindow()==handle,"Edge ist aktiver Testprozess");
      FieldTarget? field=null;
      Check(SpinWait.SpinUntil(()=>TestWindow() && (field=FieldTarget.Inspect(active))!=null,7000),
        "Leeres Formularfeld in Edge");
      const string note="Testpark 2025\nNord +14 MWh\nSüd −4 MWh";
      var review=new TextReview(new BrowserText(field!),note,Environment.TickCount64+20000);
      var sequence=GetClipboardSequenceNumber();
      Check(review.Claim(),"Einzelne Browserfreigabe");
      bool Current()
      {
        bool identity=TestWindow() && browser.MainWindowHandle==handle;
        bool focused=OfficeWindow.GetForegroundWindow()==handle;
        if(!identity || !focused)Console.WriteLine($"Window unchanged {identity}, focus unchanged {focused}");
        return identity && focused;
      }
      review.Commit(Current);
      var fields=AutomationElement.FromHandle(handle).FindAll(TreeScope.Descendants,
        new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Edit));
      var values=fields.Cast<AutomationElement>().Where(f=>f.Current.ProcessId==browser.Id && !f.Current.IsPassword)
        .Select(f=>((ValuePattern)f.GetCurrentPattern(ValuePattern.Pattern)).Current.Value.ReplaceLineEndings("\n")).ToList();
      Check(values.Contains(note) && values.Contains("Offene Frage"),"Mehrzeiliger Beitrag und Nachbarfeld erhalten");
      Check(FieldTarget.Inspect(active)==null && sequence==GetClipboardSequenceNumber(),
        "Belegtes Feld gesperrt und Zwischenablage unverändert");
      return 0;
    }
    finally
    {
      if(SpinWait.SpinUntil(()=>browser.HasExited || TestWindow(),5000) && !browser.HasExited && TestWindow())
        browser.CloseMainWindow();
    }
  }
}
