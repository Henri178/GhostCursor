using GhostCursor;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

// The extension never contacts Office. This is the second, independent
// editor in the local browser integration test. Do not attach to user Word.
internal static class BrowserWord
{
  [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint hwnd,out int pid);
  internal static int Run(int browserPid)=>OfficeFixture.Verify(suite=>Run(suite,browserPid));
  private static int Run(OfficeFixture suite,int browserPid)
  {
    if (Process.GetProcessesByName("WINWORD").Length != 0)
      throw new InvalidOperationException("Word already in use");
    dynamic word = suite.Open("Word");
    if (word.Visible || (int)word.Documents.Count != 0) throw new Exception("Word busy");
    dynamic? doc = null;
    string expected = "";
    try
    {
      doc = word.Documents.Add();
      if ((string)doc.Content.Text != "\r") throw new Exception("Unexpected template");
      Console.WriteLine("ready");
      Console.Out.Flush();
      if (Console.ReadLine() != "start") return 2;
      if ((int)word.Documents.Count != 1 || (string)doc.Content.Text != "\r")
        throw new Exception("Document changed");
      var browser = OfficeWindow.GetForegroundWindow();
      GetWindowThreadProcessId(browser,out int owner);
      using var chrome = Process.GetProcessById(browserPid);
      if (owner != browserPid || ForegroundPartner.Capture(browser)?.Window.Tool != Tool.Browser ||
          !string.Equals(chrome.MainModule?.FileName,Path.GetFullPath(Environment.GetEnvironmentVariable("GHOST_CHROMIUM")!),
            StringComparison.OrdinalIgnoreCase))
        throw new Exception("Test Chromium no longer active");
      word.Visible = true;
      nint handle = (nint)(int)doc.ActiveWindow.Hwnd;
      var source = OfficeWindow.Inspect(handle);
      if (source?.App != "WINWORD") throw new Exception("Unexpected window");
      if (OfficeWindow.GetForegroundWindow() == browser)
      {
        var view = System.Windows.Automation.AutomationElement.FromHandle(handle);
        if (view.Current.ProcessId != source.Pid || view.Current.ClassName != "OpusApp")
          throw new Exception("Word test window changed");
        view.SetFocus();
      }
      if (!SpinWait.SpinUntil(() => OfficeWindow.GetForegroundWindow() == handle, 3000))
        throw new Exception("Test Word window not active");
      long firstEdit = 0, lastEdit = 0;
      foreach (var part in new[] {"Meine ", "Notizen ", "zum ", "Testpark", " bleiben ", "erhalten."})
      {
        if (OfficeWindow.GetForegroundWindow() != handle || (int)word.Documents.Count != 1 ||
            (string)doc.Content.Text != expected + "\r")
          throw new Exception("Test interrupted");
        lastEdit = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        doc.Range(expected.Length, expected.Length).InsertAfter(part);
        if (firstEdit == 0) firstEdit = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        expected += part;
        Thread.Sleep(320);
      }
      if ((string)doc.Content.Text != expected + "\r" || OfficeWindow.GetForegroundWindow() != handle)
        throw new Exception("Text or focus changed");
      Console.WriteLine($"verified {firstEdit} {lastEdit}");
      return 0;
    }
    finally
    {
      if (doc is {} own && (string)own.Content.Text == expected + "\r") own.Close(0);
    }
  }
}
