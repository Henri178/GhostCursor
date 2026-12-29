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
  // Office applications can host multiple documents in one process. A
  // different window is necessary, but the Office adapter must also pin
  // the document and reject multiple views of that same document.
  internal bool Allows(OfficeWindow? target)=>
    target is {App:"WINWORD" or "EXCEL" or "POWERPNT"} &&
    target.Handle!=0 && target.Handle!=Window.Handle &&
    (target.Pid!=Window.Pid || Office is {} own && own.App==target.App && own.Started==target.Started);

  // Only the explicit Excel worksheet action can use the current window.
  // The Office STA must independently prove that the worksheets differ.
  internal bool SameExcelWindow(OfficeWindow? target)=>
    target is {App:"EXCEL"} && target.Handle!=0 && Office==target && Window.Handle==target.Handle;
  internal bool CurrentExcelWindow(OfficeWindow? target)=>SameExcelWindow(target) && Capture(Window.Handle)==this;

  internal bool Current(OfficeWindow? target)
  {
    if(target==null || !Allows(target))return false;
    try
    {
      return IsWindowEnabled(target.Handle) && GetAncestor(target.Handle,3)==target.Handle &&
        OfficeWindow.Inspect(target.Handle)==target && Capture(Window.Handle)==this;
    }
    catch(ArgumentException) { return false; }
    catch(InvalidOperationException) { return false; }
    catch(System.ComponentModel.Win32Exception) { return false; }
    catch(UnauthorizedAccessException) { return false; }
  }
}
