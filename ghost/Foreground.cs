using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Automation;

namespace GhostCursor;

internal static class Foreground
{
  [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint window, out int pid);
  [DllImport("user32.dll")] private static extern nint GetAncestor(nint window, uint flags);

  internal static Surface? Inspect(nint handle, OfficeWindow? office, int host, bool extended = false)
  {
    if (handle == 0) return null;
    GetWindowThreadProcessId(handle, out int pid);
    if (pid == 0) return null;
    using var p = Process.GetProcessById(pid);
    Tool? kind = pid == host ? Tool.Opensky : (office?.App ?? p.ProcessName).ToUpperInvariant() switch
    {
      "WINWORD" when office != null => Tool.Word,
      "POWERPNT" when office != null => Tool.Slides,
      "EXCEL" when office != null => Tool.Excel,
      "MSEDGE" or "CHROME" or "FIREFOX" or "BRAVE" or "VIVALDI" => Tool.Browser,
      "EXPLORER" when OfficeWindow.Class(handle) == "CabinetWClass" => Tool.Files,
      "OLK" or "OUTLOOK" => Tool.Mail,
      "NOTEPAD" or "NOTEPAD++" => Tool.Notes,
      "CODE" or "CODE - INSIDERS" or "VSCODIUM" => Tool.Code,
      "BLENDER" => Tool.Blender,
      "PHOTOSHOP" => Tool.Photoshop,
      "WINWORD" or "POWERPNT" or "EXCEL" or "EXPLORER" => null,
      _ when extended && pid != Environment.ProcessId && Additional(p.ProcessName) => Category(p.ProcessName),
      _ => null
    };
    return kind.HasValue ? new(handle, pid, p.StartTime.Ticks, kind.Value) : null;
  }

  internal static Tool Category(string process) => process.ToUpperInvariant() switch
  {
    "TEAMS" or "MS-TEAMS" or "SLACK" or "DISCORD" or "SIGNAL" or "WHATSAPP" or "TELEGRAM" => Tool.Chat,
    "NOTION" or "OBSIDIAN" or "ONENOTE" or "EVERNOTE" or "JOPLIN" or "LOGSEQ" => Tool.Notebook,
    "FIGMA" or "CANVA" or "ILLUSTRATOR" or "INDESIGN" or "INKSCAPE" or "AFFINITYDESIGNER" => Tool.Canvas,
    _ => Tool.Other
  };
  internal static bool LocalOnly(Tool tool) => tool is Tool.Other or Tool.Chat or Tool.Notebook or Tool.Canvas;
  internal static bool Additional(string name) =>
    !System.Text.RegularExpressions.Regex.IsMatch(name,
      @"password|vault|bitwarden|keepass|lastpass|dashlane|authenticat|credential|logon|consent|terminal|powershell|pwsh|conhost|^cmd$|^wsl|^ssh|putty|mstsc|remotedesktop|^lockapp|ghostcursor",
      System.Text.RegularExpressions.RegexOptions.IgnoreCase);

  internal static Sample? Capture(Surface active, OfficeWindow? office, bool mail)
  {
    if (OfficeWindow.GetForegroundWindow() != active.Handle) return null;
    if (active.Tool == Tool.Files) return Explorer(active);
    string? text = active.Tool switch
    {
      Tool.Word => SelectedWord(office!),
      Tool.Mail when mail => Outlook.ReadMail(active) ?? SelectedText(active),
      Tool.Mail or Tool.Notes or Tool.Code or Tool.Browser => SelectedText(active),
      _ when LocalOnly(active.Tool) => SelectedText(active),
      _ => null
    };
    if (string.IsNullOrWhiteSpace(text)) return null;
    if (!Drafts.Allowed(text)) throw new InvalidOperationException();
    return new(active, text.Trim());
  }

  private static string? SelectedWord(OfficeWindow window)
  {
    dynamic view = window.Bind();
    try
    {
      dynamic range = view.Selection.Range;
      int length = (int)range.End - (int)range.Start;
      return length is >= 8 and <= 4000 && (int)range.StoryType == 1 ? ((string)range.Text).TrimEnd('\r') : null;
    }
    finally { Marshal.ReleaseComObject(view); }
  }

  // Read a nonempty selection only. No fallback to Value, clipboard, full
  // document, screenshots, typing hooks or a search of unrelated windows.
  internal static string? SelectedText(Surface active)
  {
    var focus = AutomationElement.FocusedElement;
    if (focus == null || focus.Current.ProcessId != active.Pid) return null;
    var element = focus;
    TextPattern? pattern = null;
    bool bound = false;
    // Monaco nests its focused editor more than 24 UIA parents below
    // the native window. Keep the walk bounded and verify the HWND
    // before reading any selection, even for deeply nested editors.
    for (int i = 0; i < 64 && element != null; i++)
    {
      var info = element.Current;
      if (active.Tool == Tool.Other && (info.ControlType == ControlType.ToolBar || info.ControlType == ControlType.ComboBox))
        return null;
      if (info.IsPassword) throw new InvalidOperationException();
      if (info.NativeWindowHandle != 0)
      {
        if (GetAncestor(info.NativeWindowHandle, 2) != active.Handle) return null;
        bound = true;
      }
      if (pattern == null && (info.ControlType == ControlType.Document || info.ControlType == ControlType.Edit)
        && element.TryGetCurrentPattern(TextPattern.Pattern, out var value)) pattern = (TextPattern)value;
      if (info.NativeWindowHandle == active.Handle || bound && pattern != null) break;
      element = TreeWalker.RawViewWalker.GetParent(element);
    }
    if (!bound || pattern == null) return null;
    var ranges = pattern.GetSelection();
    if (ranges.Length != 1) return null;
    string text = ranges[0].GetText(4001);
    if (OfficeWindow.GetForegroundWindow() != active.Handle || text.Length > 4000) return null;
    return text.Length < 8 ? null : text;
  }

  private static Sample? Explorer(Surface active)
  {
    dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application", true)!)!;
    try
    {
      dynamic windows = shell.Windows();
      dynamic? tab = null;
      for (int i = 0; i < (int)windows.Count; i++)
      {
        dynamic w = windows.Item(i);
        if (w is null || (nint)(long)w.HWND != active.Handle) continue;
        if (tab != null) return null;
        tab = w;
      }
      if (tab == null) return null;
      dynamic items = tab.Document.SelectedItems();
      int count = items.Count;
      if (count is < 1 or > 40) return null;
      var paths = new string[count];
      for (int i = 0; i < count; i++)
      {
        dynamic item = items.Item(i);
        if (!(bool)item.IsFileSystem || (bool)item.IsFolder) return null;
        paths[i] = item.Path;
      }
      if (OfficeWindow.GetForegroundWindow() != active.Handle) return null;
      return new(active, "", paths);
    }
    finally { Marshal.ReleaseComObject(shell); }
  }
}
