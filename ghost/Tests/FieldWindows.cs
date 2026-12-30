using GhostCursor;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Threading;

// Two files in the same instance of each Office program. All input is made
// through the objects created below, never the system keyboard or clipboard.
internal sealed class FieldWindows(string folder,OfficeFixture fixture)
{
  [DllImport("user32.dll")] private static extern uint GetClipboardSequenceNumber();
  [DllImport("user32.dll",CharSet=CharSet.Unicode)] private static extern nint FindWindowEx(nint root,nint after,string kind,string? title);
  [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint window,out int pid);
  internal static int Run(string directory,bool excelOnly=false)
  {
    if(Directory.Exists(directory))throw new IOException("New directory required");
    string root=Directory.CreateDirectory(directory).FullName;
    // Let each application's process exit before starting the next one.
    int RunOne(Action<FieldWindows> test)=>OfficeFixture.Verify(owner=>
    {
      var suite=new FieldWindows(root,owner);
      test(suite);
      return suite.errors;
    });
    int failures=RunOne(test=>test.Excel());
    if(excelOnly)return failures;
    return failures+RunOne(test=>test.Word())+RunOne(test=>test.Slides());
  }

  private int errors;
  private string FileAt(string name)=>Path.Combine(folder,name);
  private static void Check(bool ok,string label)
  {
    Console.WriteLine((ok?"OK ":"FAIL ")+label);
    if(!ok)throw new Exception(label);
  }

  private static void Blocked(Action action,string label)
  {
    try { action(); }
    catch(InvalidOperationException) { Check(true,label);return; }
    throw new Exception(label);
  }

  private static readonly Selection Data=Selection.Read(new object[,]{
    {"Woche","Plan","Ist"},{"Montag",12d,10d},{"Dienstag",8d,11d},{"Mittwoch",5d,6d}},"A1:C4")!;

  private static OfficeWindow View(string app,nint handle)
  {
    var window=OfficeWindow.Inspect(handle)??throw new InvalidOperationException("Office window missing");
    if(window.App!=app)throw new InvalidOperationException("Unexpected app");
    FieldEnergy.Front(window);
    return window;
  }

  private bool WhileEditing(OfficeWindow target,OfficeWindow active,Action edit,
    Func<ForegroundPartner,Func<bool>,bool> write)
  {
    string name=active.App;
    Check(active.Pid==target.Pid && active.Handle!=target.Handle,name+" · zwei Fenster derselben Instanz");
    var partner=ForegroundPartner.Capture(active.Handle)??throw new InvalidOperationException("No foreground");
    var sequence=GetClipboardSequenceNumber();
    using var monitor=new FieldSlides.Monitor(active.Handle);
    int probes=0;
    bool Current()
    {
      if(monitor.Switches!=0 || OfficeWindow.GetForegroundWindow()!=active.Handle)return false;
      if(++probes==3)edit();
      return true;
    }
    bool written=false;
    try { written=write(partner,Current); }
    catch(Exception ex) { Console.WriteLine("Hinweis "+name+" · "+ex.GetType().Name+" · "+ex.Message); }
    Thread.Sleep(150);
    Check(OfficeWindow.GetForegroundWindow()==active.Handle && monitor.Switches==0 &&
      sequence==GetClipboardSequenceNumber(),name+" · Vordergrund und Zwischenablage unverändert");
    if(!written || probes<3)
    {
      Console.WriteLine("FAIL "+name+" · Übergabe ins zweite Dokument");
      errors++;return false;
    }
    Check(true,name+" · Eingabe während der Übergabe ins zweite Dokument");
    return true;
  }

  private void Excel()
  {
    dynamic app=fixture.Open("Excel");
    dynamic? output=null,notes=null;
    try
    {
      app.Visible=true;
      output=app.Workbooks.Add();
      dynamic sheet=output.Worksheets[1];
      sheet.Range["A1"].Value2="Wochenstand";
      output.SaveAs(FileAt("Wochenstand.xlsx"),51);
      sheet.Range["B3:D6"].Select();
      var table=ExcelTable.Prepare(Data);
      dynamic second=output.NewWindow();
      try
      {
        sheet.Range["B3:D6"].Select();
        var duplicate=View("EXCEL",(nint)(int)app.Hwnd);
        Check((int)output.Windows.Count==2,"Excel · parallele Ansicht geöffnet");
        Blocked(()=>OfficeText.Capture(duplicate,table),"Excel · zwei Ansichten derselben Datei gesperrt");
      }
      finally { second.Close(false); }
      sheet.Range["B3:D6"].Select();
      var target=View("EXCEL",(nint)(int)app.Hwnd);
      var interrupted=new TextReview(OfficeText.Capture(target,table),table.Body,Environment.TickCount64+120000);
      sheet.Range["A9"].Select();
      notes=app.Workbooks.Add();
      dynamic own=notes.Worksheets[1];
      own.Range["B3"].Value2="Meine Bearbeitung";
      notes.SaveAs(FileAt("Aufgaben.xlsx"),51);
      own.Range["F4"].Select();
      var active=View("EXCEL",(nint)(int)app.Hwnd);
      var front=ForegroundPartner.Capture(active.Handle)!;
      using(var watch=new ForegroundWatch(front))
      {
        Check(interrupted.Claim() && watch.Steady,"Fensterwechsel · eindeutiger Start");
        int checks=0;
        bool Current()
        {
          if(++checks==3)
          {
            output.Activate();
            FieldEnergy.Front(target);
            notes.Activate();
            FieldEnergy.Front(active);
            // Same STA in this fixture. In the app WPF continues pumping
            // foreground notifications during a worker's Office calls.
            var dispatcher=Dispatcher.CurrentDispatcher;
            var limit=System.Diagnostics.Stopwatch.StartNew();
            while(watch.Steady && limit.ElapsedMilliseconds<1800)
              dispatcher.Invoke(()=>Thread.Sleep(10),DispatcherPriority.Background);
            Check(front.Current(target) && !watch.Steady,
              "Kurzer Fensterwechsel erkannt, obwohl wieder dieselbe Mappe aktiv ist");
          }
          return watch.Steady;
        }
        Blocked(()=>interrupted.CommitBeside(front,Current),"Kurzzeitiger Fensterwechsel sperrt die Freigabe");
        Check(checks==3 && !interrupted.Claim() && table.Empty((object)sheet.Range["B3:D6"].Value2),
          "Kein Eintrag und keine automatische Wiederholung nach der Rückkehr");
      }
      output.Activate();
      FieldEnergy.Front(target);
      sheet.Range["B3:D6"].Select();
      var review=new TextReview(OfficeText.Capture(target,table),table.Body,Environment.TickCount64+120000);
      sheet.Range["A9"].Select();
      notes.Activate();
      FieldEnergy.Front(active);
      Check(review.Claim(),"Excel · einmalige Freigabe");
      if(!WhileEditing(target,active,()=>own.Range["D5"].Value2="Lieferung klären",review.CommitBeside))return;
      Check((string)app.ActiveWorkbook.FullName==FileAt("Aufgaben.xlsx") && (string)app.Selection.Address=="$F$4" &&
        (string)output.Windows[1].Selection.Address=="$A$9","Excel · beide Arbeitspositionen erhalten");
      output.Save();notes.Save();
      output.Close(false);output=null;
      notes.Close(false);notes=null;
      output=app.Workbooks.Open(FileAt("Wochenstand.xlsx"),0,true);
      notes=app.Workbooks.Open(FileAt("Aufgaben.xlsx"),0,true);
      Check(table.Matches((object)output.Worksheets[1].Range["B3:D6"].Value2) &&
        (string)notes.Worksheets[1].Range["D5"].Value2=="Lieferung klären" &&
        (string)notes.Worksheets[1].Range["B3"].Value2=="Meine Bearbeitung" &&
        notes.Worksheets[1].Range["C4"].Value2==null,"Excel · nur die freigegebene Mappe enthält die Tabelle");
    }
    finally { if(notes!=null)notes.Close(false);if(output!=null)output.Close(false); }
  }

  private void Word()
  {
    dynamic app=fixture.Open("Word");
    dynamic? output=null,notes=null;
    try
    {
      app.Visible=true;
      output=app.Documents.Add();
      output.Content.Text="Wochenbericht\r\rRückfragen";
      output.SaveAs2(FileAt("Wochenbericht.docx"),16);
      dynamic second=output.ActiveWindow.NewWindow();
      try
      {
        output.Paragraphs[2].Range.Select();app.Selection.Collapse(1);
        var duplicate=View("WINWORD",(nint)(int)app.ActiveWindow.Hwnd);
        Check((int)output.Windows.Count==2,"Word · parallele Ansicht geöffnet");
        Blocked(()=>OfficeText.Capture(duplicate),"Word · zwei Ansichten derselben Datei gesperrt");
      }
      finally { second.Close(0); }
      output.Paragraphs[2].Range.Select();app.Selection.Collapse(1);
      var target=View("WINWORD",(nint)(int)output.ActiveWindow.Hwnd);
      const string text="Dienstag wurden drei Aufträge mehr als geplant abgeschlossen.";
      var review=new TextReview(OfficeText.Capture(target),text,Environment.TickCount64+120000);
      output.Paragraphs[3].Range.Select();app.Selection.Collapse(1);
      notes=app.Documents.Add();
      notes.Content.Text="Telefonat";
      notes.SaveAs2(FileAt("Gespräch.docx"),16);
      var active=View("WINWORD",(nint)(int)notes.ActiveWindow.Hwnd);
      notes.Range(9,9).Select();
      dynamic cursor=notes.ActiveWindow.Selection;
      Check(review.Claim(),"Word · einmalige Freigabe");
      if(!WhileEditing(target,active,()=>cursor.TypeText(" am Dienstag"),review.CommitBeside))return;
      Check((string)app.ActiveDocument.FullName==FileAt("Gespräch.docx") &&
        (int)cursor.Start=="Telefonat am Dienstag".Length && (int)cursor.End==(int)cursor.Start,
        "Word · unveränderte Schreibposition");
      cursor.TypeText(" um 10 Uhr");
      output.Save();notes.Save();
      output.Close(0);output=null;
      notes.Close(0);notes=null;
      output=app.Documents.Open(FileAt("Wochenbericht.docx"),false,true,false);
      notes=app.Documents.Open(FileAt("Gespräch.docx"),false,true,false);
      Check((string)output.Content.Text=="Wochenbericht\r"+text+"\rRückfragen\r" &&
        (string)notes.Content.Text=="Telefonat am Dienstag um 10 Uhr\r","Word · beide Dokumente nach erneutem Öffnen");
    }
    finally { if(notes!=null)notes.Close(0);if(output!=null)output.Close(0); }
  }

  private OfficeWindow Deck(string file)
  {
    using var process=System.Diagnostics.Process.GetProcessesByName("POWERPNT").Single();
    nint window=0;
    while((window=FindWindowEx(0,window,"PPTFrameClass",null))!=0)
    {
      GetWindowThreadProcessId(window,out int pid);
      if(pid!=process.Id || OfficeWindow.Inspect(window) is not {} candidate)continue;
      dynamic view=candidate.Bind();
      try { if((string)view.Presentation.FullName==FileAt(file))return View("POWERPNT",window); }
      finally { Marshal.ReleaseComObject(view); }
    }
    throw new Exception("Test deck not found");
  }

  private void Slides()
  {
    dynamic app=fixture.Open("PowerPoint");
    dynamic? output=null,notes=null;
    try
    {
      output=app.Presentations.Add(-1);
      output.Slides.Add(1,12);
      int last=output.Slides.Add(2,12).SlideID;
      output.SaveAs(FileAt("Wochenvergleich.pptx"),24);
      dynamic second=output.NewWindow();
      try
      {
        var duplicate=Deck("Wochenvergleich.pptx");
        Check((int)output.Windows.Count==2,"PowerPoint · parallele Ansicht geöffnet");
        Blocked(()=>SlideAnchor.Capture(duplicate,1),"PowerPoint · zwei Ansichten derselben Datei gesperrt");
      }
      finally { second.Close(); }
      output.Windows[1].View.GotoSlide(2);
      var target=Deck("Wochenvergleich.pptx");
      var plan=ParallelPlan.Prepare(WorkInput.FromOffice(Data,Design.Default)!,default);
      var draft=SlideReview.Prepare(plan);
      var placement=new SlidePlacement();
      var id=placement.Reset();
      var review=placement.Show(id,SlideAnchor.Capture(target,1),draft,Design.Default)!;
      notes=app.Presentations.Add(-1);
      dynamic line=notes.Slides.Add(1,12).Shapes.AddTextbox(1,55,80,610,110);
      line.TextFrame.TextRange.Text="Nächster Termin";
      notes.SaveAs(FileAt("Agenda.pptx"),24);
      notes.Windows[1].Activate();
      var active=Deck("Agenda.pptx");
      line.TextFrame.TextRange.Characters(1,8).Select();
      Check(placement.Claim(id,review),"PowerPoint · einmalige Freigabe");
      if(!WhileEditing(target,active,()=>line.TextFrame.TextRange.InsertAfter(" am Mittwoch"),
         (front,current)=>placement.InsertBeside(id,review,front,current)))return;
      Check((string)app.ActivePresentation.FullName==FileAt("Agenda.pptx") &&
        (int)output.Windows[1].View.Slide.SlideID==last && (int)notes.Windows[1].Selection.Type==3 &&
        (string)notes.Windows[1].Selection.TextRange.Text=="Nächster","PowerPoint · Textmarkierung und Zielfolie erhalten");
      output.Save();notes.Save();
      output.Close();output=null;
      notes.Close();notes=null;
      output=app.Presentations.Open(FileAt("Wochenvergleich.pptx"),-1,0,0);
      notes=app.Presentations.Open(FileAt("Agenda.pptx"),-1,0,0);
      Check((int)output.Slides.Count==2+draft.Pages!.Length && (int)output.Slides[2+draft.Pages.Length].SlideID==last &&
        (int)notes.Slides.Count==1 && (string)notes.Slides[1].Shapes[1].TextFrame.TextRange.Text=="Nächster Termin am Mittwoch",
        "PowerPoint · beide Präsentationen nach erneutem Öffnen");
    }
    finally
    {
      if(notes!=null){notes.Saved=-1;notes.Close();}
      if(output!=null){output.Saved=-1;output.Close();}
    }
  }
}
