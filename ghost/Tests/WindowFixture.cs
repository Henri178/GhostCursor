using GhostCursor;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Native = Interop.UIAutomationClient;

// Only the two test processes created by scripts/ghost-window.js. In
// particular, never activate a window to make a failing focus test pass.
internal static class WindowFixture
{
  internal static Process Open(int pid, nint handle)
  {
    var window = Process.GetProcessById(pid);
    if (handle != 0 && window.MainWindowHandle == handle &&
        window.ProcessName.Equals("electron", StringComparison.OrdinalIgnoreCase) &&
        window.MainWindowTitle.StartsWith("GhostCursor Test", StringComparison.Ordinal))
      return window;
    window.Dispose();
    throw new Exception("Testfenster nicht eindeutig");
  }

  internal static int Run(int pid, int host, nint handle, int seconds)
  {
    using var surface = Open(host, handle);
    using var panel = Process.GetProcessById(pid);
    if (panel.ProcessName != "GhostCursor" || panel.StartTime < surface.StartTime ||
        panel.StartTime < DateTime.Now.AddMinutes(-1) || seconds is not (15 or 50))
      throw new Exception("Test companion not available");

    var uia = (Native.IUIAutomation2)new Native.CUIAutomation8();
    uia.AutoSetFocus = 0;
    if (uia.AutoSetFocus != 0) throw new Exception("Test driver forces focus");
    Console.InputEncoding = new UTF8Encoding(false);
    while (Console.ReadLine() is string line)
    {
      using var step = JsonDocument.Parse(line);
      var name = step.RootElement.GetProperty("name").GetString()!;
      var action = step.RootElement.GetProperty("action").GetString();
      var condition = uia.CreatePropertyCondition(Native.UIA_PropertyIds.UIA_NamePropertyId, name);
      var until = Environment.TickCount64 + seconds * 1000;
      Native.IUIAutomationElement? control = null;
      while (Environment.TickCount64 < until)
      {
        panel.Refresh();
        if (panel.HasExited || surface.HasExited) throw new Exception("Test process stopped");
        if (OfficeWindow.GetForegroundWindow() != handle) throw new Exception("Test window inactive");
        if (panel.MainWindowHandle != 0)
        {
          var root = uia.ElementFromHandle(panel.MainWindowHandle);
          if (root.CurrentProcessId != pid) throw new Exception("Unexpected test window");
          var candidate = root.FindFirst(Native.TreeScope.TreeScope_Descendants, condition);
          if (candidate != null && (action == "show" || candidate.CurrentIsEnabled != 0))
          {
            control = candidate;
            break;
          }
        }
        Thread.Sleep(100);
      }
      if (control == null || control.CurrentProcessId != pid || OfficeWindow.GetForegroundWindow() != handle)
        throw new Exception("Missing or inactive test control");
      switch (action)
      {
        case "show": break;
        case "toggle":
          ((Native.IUIAutomationTogglePattern)control.GetCurrentPattern(Native.UIA_PatternIds.UIA_TogglePatternId)).Toggle();
          break;
        case "invoke":
          ((Native.IUIAutomationInvokePattern)control.GetCurrentPattern(Native.UIA_PatternIds.UIA_InvokePatternId)).Invoke();
          break;
        case "set":
        case "check":
          var sample = name switch {
            "KI-Entwurf bearbeiten" => "Gekürzte Mail für das Testteam",
            "Mail bearbeiten" => "Bitte die Messwerte für Nord vor der Jahresrunde bestätigen.",
            "Dein Beitrag zum Entwurf" => "Eigener Text bleibt lokal",
            _ => throw new Exception("Unexpected test field")
          };
          var field = (Native.IUIAutomationValuePattern)control.GetCurrentPattern(Native.UIA_PatternIds.UIA_ValuePatternId);
          if (action == "set") field.SetValue(sample);
          else if (field.CurrentValue != sample) throw new Exception("Changed local text");
          break;
        default: throw new Exception("Unknown test action");
      }
      Console.WriteLine("done");
    }
    return 0;
  }
}
