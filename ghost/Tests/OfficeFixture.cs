using System.Diagnostics;
using System.Runtime.InteropServices;

// Ownership is limited to applications started by this test. Never attach
// to an existing instance for cleanup, never kill processes and never ask
// Office to close someone else's workbook, protected view or document.
internal sealed class OfficeFixture
{
  private readonly List<(string Name,Process Child,object App)> owned=[];

  internal dynamic Open(string name)
  {
    var processName=name switch
    {
      "Excel"=>"EXCEL", "Word"=>"WINWORD", "PowerPoint"=>"POWERPNT",
      _=>throw new ArgumentException(nameof(name))
    };
    if(Process.GetProcessesByName(processName).Length!=0)
      throw new InvalidOperationException(name+" läuft bereits");
    var app=Activator.CreateInstance(Type.GetTypeFromProgID(name+".Application",true)!)!;
    var child=Process.GetProcessesByName(processName).Single();
    // Open a handle now. A later PID lookup might refer to a different app.
    _=child.Handle;
    owned.Add((name,child,app));
    return app;
  }

  internal static int Verify(Func<OfficeFixture,int> run)
  {
    var owner=new OfficeFixture();
    int result=1;
    var errors=new List<Exception>();
    // Office can retain references until the creating STA has exited.
    // Wait for process exit outside that apartment, on the test owner.
    var thread=new Thread(()=>
    {
      try { result=run(owner); }
      catch(Exception ex) { errors.Add(ex); }
      try { owner.Release(errors); }
      catch(Exception ex) { errors.Add(ex); }
    });
    thread.SetApartmentState(ApartmentState.STA);
    thread.Start();
    thread.Join();
    foreach(var (name,child,_) in owner.owned)
    {
      using(child)
      {
        if(!child.WaitForExit(15000))
          errors.Add(new TimeoutException(name+" noch geöffnet"));
        else if(child.ExitCode!=0)
          errors.Add(new InvalidOperationException($"{name} · Prozessende 0x{child.ExitCode:X8}"));
        else Console.WriteLine(name+" · Testprozess regulär beendet");
      }
    }
    if(errors.Count!=0)throw new AggregateException(errors);
    return result;
  }

  private void Release(List<Exception> errors)
  {
    // Return from the fixture body before draining any temporary views,
    // sheets, shapes and ranges. Excel was crashing during STA shutdown
    // after a successful workbook reopen and an apparently successful Quit.
    Drain();
    foreach(var (name,child,app) in Enumerable.Reverse(owned))
    {
      try
      {
        if(child.HasExited)throw new InvalidOperationException(name+" vorzeitig beendet");
        Close(name,app);
      }
      catch(Exception ex) { errors.Add(ex); }
      finally
      {
        if(Marshal.IsComObject(app))Marshal.FinalReleaseComObject(app);
      }
    }
    Drain();
  }

  private static void Close(string name,dynamic app)
  {
    int count=name switch
    {
      "Word"=>(int)app.Documents.Count,
      "Excel"=>(int)app.Workbooks.Count,
      "PowerPoint"=>(int)app.Presentations.Count,
      _=>throw new ArgumentException(nameof(name))
    };
    if(count!=0 || (int)app.ProtectedViewWindows.Count!=0)
      throw new InvalidOperationException(name+" hat noch offene Dokumente");
    if(name=="Word")app.Quit(0);
    else app.Quit();
  }

  internal static void Drain()
  {
    GC.Collect();
    GC.WaitForPendingFinalizers();
    GC.Collect();
    GC.WaitForPendingFinalizers();
  }
}
