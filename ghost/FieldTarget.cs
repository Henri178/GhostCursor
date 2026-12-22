using System.Runtime.InteropServices;
using System.Windows.Automation;

namespace GhostCursor;

// Store identity only. Reacquire the focused control immediately before a
// single explicit write. Never type keys or press Enter as a fallback.
internal record FieldTarget(Surface Window, string Identity)
{
  [DllImport("user32.dll")] private static extern bool SetForegroundWindow(nint hwnd);
  [DllImport("user32.dll")] private static extern nint GetAncestor(nint hwnd, uint flags);

  private static (FieldTarget? Target, ValuePattern? Value) Resolve(Surface active)
  {
    if (active.Tool is not (Tool.Browser or Tool.Notes) && !Foreground.LocalOnly(active.Tool) ||
        OfficeWindow.GetForegroundWindow() != active.Handle) return default;
    var edit = AutomationElement.FocusedElement;
    if (edit == null) return default;
    var info = edit.Current;
    if (info.ProcessId != active.Pid || !info.HasKeyboardFocus || info.IsPassword ||
        !info.IsEnabled || info.IsOffscreen || info.ControlType != ControlType.Edit) return default;
    bool bound = false, document = false;
    var element = edit;
    for (int i = 0; i < 64 && element != null; i++)
    {
      var parent = element.Current;
      if (parent.IsPassword || parent.ProcessId != active.Pid ||
          parent.ControlType == ControlType.ToolBar || parent.ControlType == ControlType.ComboBox) return default;
      if (parent.ControlType == ControlType.Document) document = true;
      if (parent.NativeWindowHandle != 0)
      {
        if (GetAncestor(parent.NativeWindowHandle, 2) != active.Handle) return default;
        bound = true;
        if (active.Tool != Tool.Browser || document) break;
      }
      element = TreeWalker.RawViewWalker.GetParent(element);
    }
    if (!bound || active.Tool == Tool.Browser && !document) return default;
    var id = edit.GetRuntimeId();
    if (id == null || id.Length == 0 ||
        !edit.TryGetCurrentPattern(TextPattern.Pattern, out var text) ||
        !edit.TryGetCurrentPattern(ValuePattern.Pattern, out var pattern)) return default;
    var value = (ValuePattern)pattern;
    // Chromium exposes an object replacement marker for an empty textarea.
    // Accept only this single marker and still require an empty ValuePattern.
    var preview = ((TextPattern)text).DocumentRange.GetText(2);
    if (value.Current.IsReadOnly || preview is not ("" or "\uFFFC") ||
        value.Current.Value != "" || !edit.Current.HasKeyboardFocus ||
        OfficeWindow.GetForegroundWindow() != active.Handle) return default;
    return (new(active, string.Join(".",id)), value);
  }

  internal static FieldTarget? Inspect(Surface active)
  {
    try { return Resolve(active).Target; }
    catch (Exception e) when (e is ElementNotAvailableException or InvalidOperationException or
      COMException or NotSupportedException or UnauthorizedAccessException) { return null; }
  }

  internal void Fill(string body, nint panel, Func<bool> valid)
  {
    if (!valid() || !Drafts.Allowed(body)) throw new InvalidOperationException();
    var foreground = OfficeWindow.GetForegroundWindow();
    if (foreground != Window.Handle && (foreground != panel || panel == 0 || !SetForegroundWindow(Window.Handle)))
      throw new InvalidOperationException();
    if (Foreground.Inspect(Window.Handle, null, 0, true) != Window) throw new InvalidOperationException();
    var fresh = Resolve(Window);
    if (fresh.Target != this || fresh.Value == null || !valid() ||
        fresh.Value.Current.Value != "" || OfficeWindow.GetForegroundWindow() != Window.Handle)
      throw new InvalidOperationException();
    fresh.Value.SetValue(body);
  }
}
