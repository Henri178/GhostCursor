using System.Runtime.InteropServices;

namespace GhostCursor;

// Identity of the window where the person is still working. This is never
// an input target. Do not query titles, page contents, editor paths or controls
// outside Office. Existing Office checks also bind the document caption.
internal sealed record ForegroundPartner(Surface Window,string Class,OfficeWindow? Office)
{
  [DllImport("user32.dll")] private static extern bool IsWindowEnabled(nint hwnd);
  [DllImport("user32.dll")] private static extern bool IsWindowVisible(nint hwnd);
  [DllImport("user32.dll")] private static extern nint GetAncestor(nint hwnd,uint flags);

  internal static bool Supported(Tool app,string type)=>app switch
  {
    Tool.Word=>type=="OpusApp",
    Tool.Excel=>type=="XLMAIN",
    Tool.Slides=>type=="PPTFrameClass",
    Tool.Browser=>type is "Chrome_WidgetWin_1" or "MozillaWindowClass",
    Tool.Code=>type=="Chrome_WidgetWin_1",
    Tool.Notes=>type is "Notepad" or "Notepad++",
    _=>false
  };

  internal static ForegroundPartner? Capture(nint handle)
  {
    try
    {
      if(handle==0 || OfficeWindow.GetForegroundWindow()!=handle ||
         !IsWindowEnabled(handle) || !IsWindowVisible(handle) ||
         GetAncestor(handle,3)!=handle)return null; // GA_ROOTOWNER excludes owned dialogs.
      string type=OfficeWindow.Class(handle);
      var office=OfficeWindow.Inspect(handle);
      if(Foreground.Inspect(handle,office,-1) is not {} window ||
         !Supported(window.Tool,type) || window.Pid==Environment.ProcessId ||
         OfficeWindow.GetForegroundWindow()!=handle)return null;
      return new(window,type,office);
    }
    catch(ArgumentException) { return null; }
    catch(InvalidOperationException) { return null; }
    catch(System.ComponentModel.Win32Exception) { return null; }
    catch(UnauthorizedAccessException) { return null; }
  }
  internal bool Allows(string? target)=>target is "WINWORD" or "EXCEL" or "POWERPNT" && target!=Office?.App;
  internal bool Current(string? target)=>Allows(target) && Capture(Window.Handle)==this;
}
