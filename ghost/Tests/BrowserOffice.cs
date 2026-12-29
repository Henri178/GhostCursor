using GhostCursor;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

// Independent helper for the local browser fixture. There are no global
// keystrokes, browser-window activation calls or connections to existing Office.
internal static class BrowserOffice
{
  [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint hwnd,out int pid);
  [DllImport("user32.dll")] private static extern uint GetClipboardSequenceNumber();
  [DllImport("user32.dll")] private static extern bool IsWindowVisible(nint handle);

  private static void Signal(string value)
  {
    Console.WriteLine(value);
    Console.Out.Flush();
  }
  private static void Require(bool ok,string condition)
  {
    if(!ok)throw new InvalidOperationException(condition);
  }

  internal static int Run(string directory)=>OfficeFixture.Verify(suite=>Run(suite,directory));
  private static int Run(OfficeFixture suite,string directory)
  {
    var path=Path.GetFullPath(directory);
    Require(!path.StartsWith(@"\\") && !File.Exists(path) && !Directory.Exists(path) &&
      !Process.GetProcessesByName("WINWORD").Any() && !Process.GetProcessesByName("POWERPNT").Any(),
      "A new local directory and unused Word and PowerPoint are required");
    Directory.CreateDirectory(path);
    var previous=Process.GetProcessesByName("EXCEL").Select(p=>p.Id).ToHashSet();
    dynamic excel=suite.Open("Excel");
    GetWindowThreadProcessId((nint)(int)excel.Hwnd,out int pid);
    Require(pid>0 && !previous.Contains(pid) && (int)excel.Workbooks.Count==0,"Test Excel not isolated");
    dynamic? book=null,word=null,doc=null,deck=null;
    string slides=Path.Combine(path,"Jahresrunde.pptx");
    const string heading="Jahresvergleich Testpark", note="Eigene Notiz bleibt erhalten.";
    string expected=heading+"\r\r"+note+"\r";
    string workbook=Path.Combine(path,"Testpark.xlsx"), report=Path.Combine(path,"Ergebnis.docx");
    try
    {
      book=excel.Workbooks.Add();
      dynamic sheet=book.Worksheets[1];
      sheet.Range["A1:C4"].Value2=new object[,]{
        {"Testpark","2024 · MWh","2025 · MWh"},{"Nord",30,49},{"Süd",52,48},{"West",17,20}};
      sheet.Range["A:F"].ColumnWidth=20;
      sheet.Range["E2"].Value2="Bearbeitung";
      sheet.Range["E3"].Value2="Status";
      sheet.Range["E4"].Value2="Rückfrage";
      sheet.Range["F2"].Value2=note;
      sheet.Range["F:F"].ColumnWidth=50;
      book.SaveAs(workbook,51);
      excel.Visible=true;
      sheet.Range["A1:C4"].Select();
      var xl=OfficeWindow.Inspect((nint)(int)excel.Hwnd)!;
      Require(xl.Pid==pid && (string)book.FullName==workbook,"Unexpected workbook");
      var input=WorkInput.FromOffice(xl.Capture()!.Data,Design.Default)!;
      var plan=ParallelPlan.Prepare(input,default);
      plan.Follow(Tool.Word);
      plan.Revise(plan.Current.Body+"\n\nFür die Jahresrunde im Januar.");
      var text=plan.ForExport.Body;
      Require(text.Contains("+19,0 MWh") && text.Contains("Januar"),"Wrong report");
      var until=Environment.TickCount64+120000;
      sheet.Range["F3"].Select();
      var status=new TextReview(OfficeText.Capture(xl),"Jahresbericht vorbereitet",until);
      sheet.Range["F4"].Select();
      var collision=new TextReview(OfficeText.Capture(xl),"Vorschlag für das Team",until);
      sheet.Range["J2:L5"].Select();
      var table=ExcelTable.Prepare(input.Data!);
      var rows=new TextReview(OfficeText.Capture(xl,table),table.Body,until);
      sheet.Range["F2"].Select();
      sheet.Range["F4"].Value2="Bereits selbst ausgefüllt";
      book.Save();

      Require(!Process.GetProcessesByName("WINWORD").Any(),"Word became busy");
      dynamic app=suite.Open("Word");
      Require(!app.Visible && (int)app.Documents.Count==0,"Test Word not isolated");
      word=app;
      doc=app.Documents.Add();
      Require((string)doc.Content.Text=="\r","Unexpected Word template");
      doc.Content.Text=expected.TrimEnd('\r');
      doc.SaveAs2(report,16);
      app.Visible=true;
      doc.Paragraphs[2].Range.Select();
      app.Selection.Collapse(1);
      var win=OfficeWindow.Inspect((nint)(int)doc.ActiveWindow.Hwnd)!;
      var paragraph=new TextReview(OfficeText.Capture(win),text,until);
      doc.Paragraphs[3].Range.Select();
      app.Selection.Collapse(1);
      int caret=(int)app.Selection.Start;
      Require((string)doc.Content.Text==expected && (string)doc.FullName==report,"Unexpected Word draft");
      Require(!Process.GetProcessesByName("POWERPNT").Any(),"PowerPoint became busy");
      dynamic power=suite.Open("PowerPoint");
      Require((int)power.Presentations.Count==0,"Test PowerPoint not isolated");
      deck=power.Presentations.Add(-1);
      deck.Slides.Add(1,12);
      int finalSlide=(int)deck.Slides.Add(2,12).SlideID;
      deck.Windows[1].View.GotoSlide(2);
      deck.SaveAs(slides);
      var window=OfficeWindow.Inspect(Process.GetProcessesByName("POWERPNT").Single().MainWindowHandle)!;
      var placement=new SlidePlacement();
      var draft=SlideReview.Prepare(plan);
      var token=placement.Reset();
      var held=placement.Show(token,SlideAnchor.Capture(window,1),draft,Design.Default)!;
      token=placement.Reset();
      Require(draft.Pages?.Length==3 && held.Anchor.After.Document==slides,"Unexpected PowerPoint draft");
      Signal("ready");
      if(!int.TryParse(Console.ReadLine(),out int browserPid) || browserPid<=0)return 2;
      var handle=OfficeWindow.GetForegroundWindow();
      GetWindowThreadProcessId(handle,out int activePid);
      Require(activePid==browserPid && OfficeWindow.Class(handle)=="Chrome_WidgetWin_1",
        "Test Chromium must be the foreground application");
      using var chrome=Process.GetProcessById(browserPid);
      Require(string.Equals(chrome.MainModule?.FileName,Path.GetFullPath(Environment.GetEnvironmentVariable("GHOST_CHROMIUM")!),
        StringComparison.OrdinalIgnoreCase),"Wrong Chromium process");
      Require(SpinWait.SpinUntil(()=>IsWindowVisible(handle) || OfficeWindow.GetForegroundWindow()!=handle,4000) &&
        OfficeWindow.GetForegroundWindow()==handle,"Test Chromium did not become visible in the foreground");
      var beside=ForegroundPartner.Capture(handle) ?? throw new Exception("Active test browser unavailable");
      Require(beside.Window.Tool==Tool.Browser && beside.Office==null && beside.Window.Pid==browserPid,
        "Expected Chromium identity");
      var stale=beside with { Window=beside.Window with { Born=beside.Window.Born-1 } };
      Require(!stale.Current("WINWORD") && !stale.Current("EXCEL") && !stale.Current("POWERPNT"),"Reused native window accepted");
      var clipboard=GetClipboardSequenceNumber();
      using(var monitor=new FieldSlides.Monitor(handle))
      {
        void Apply(TextReview review,string phase)
        {
          Require(review.Claim() && !review.Claim(),"Duplicate review");
          bool waiting=true;
          bool Active()
          {
            if(waiting)
            {
              waiting=false;
              Signal("during-"+phase);
              if(Console.ReadLine()!="continue-"+phase)return false;
            }
            return monitor.Switches==0;
          }
          Require(review.CommitBeside(beside,Active) && monitor.Switches==0,"Office took the foreground");
        }
        Apply(paragraph,"word");
        expected=heading+"\r"+text.ReplaceLineEndings("\r")+"\r"+note+"\r";
        Require((string)doc.Content.Text==expected && (int)app.Selection.Start==caret+text.Length,
          "Word text or caret changed");
        Apply(status,"excel");
        Require((string)sheet.Range["F3"].Value2=="Jahresbericht vorbereitet" &&
          ((string)excel.Selection.Address).Replace("$","")=="F2","Wrong Excel location");
        Require(collision.Claim(),"Review expired");
        bool blocked=false;
        try { collision.CommitBeside(beside,()=>monitor.Switches==0); }
        catch(InvalidOperationException){blocked=true;}
        Require(blocked && (string)sheet.Range["F4"].Value2=="Bereits selbst ausgefüllt","Overwrote concurrent edit");
        Apply(rows,"table");
        Require((string)excel.Selection.Address=="$F$2" && table.Matches((object)sheet.Range["J2:L5"].Value2),
          "Excel table or selection differs");
        Require(placement.Restore(token,held) && placement.Claim(token,held),"Cannot resume slide preview");
        int interleaved=0;
        bool Working()
        {
          if(monitor.Switches!=0 || !beside.Current("POWERPNT"))return false;
          if(interleaved<3 && (int)deck.Slides.Count==3+interleaved)
          {
            Signal("during-slides-"+interleaved);
            if(Console.ReadLine()!="continue-slides-"+interleaved)return false;
            interleaved++;
          }
          return monitor.Switches==0;
        }
        Require(placement.InsertBeside(token,held,beside,Working) && interleaved==3 &&
          (int)deck.Windows[1].View.Slide.SlideID==finalSlide,"PowerPoint changed the working position");
        Require(monitor.Switches==0 && OfficeWindow.GetForegroundWindow()==handle &&
          GetClipboardSequenceNumber()==clipboard,"Focus or clipboard changed");
        Signal("written");
        Require(Console.ReadLine()=="verify" && monitor.Switches==0 && OfficeWindow.GetForegroundWindow()==handle,
          "Focus interrupted");
      }
      doc.Save();
      book.Save();
      deck.Save();
      deck.Close();deck=null;
      doc.Close(0);doc=null;
      book.Close(false);book=null;
      doc=app.Documents.Open(report);
      book=excel.Workbooks.Open(workbook);
      dynamic saved=book.Worksheets[1];
      deck=power.Presentations.Open(slides,-1,0,0);
      Require((int)deck.Slides.Count==5 && (int)deck.Slides[5].SlideID==finalSlide &&
        (string)deck.Slides[2].Shapes["GC Wert 1"].TextFrame.TextRange.Text=="+19,0 MWh" &&
        (string)deck.Slides[3].Shapes["GC Wert 1"].TextFrame.TextRange.Text=="30" &&
        (string)deck.Slides[4].Shapes["GC Wert 1"].TextFrame.TextRange.Text=="49",
        "Reopened presentation differs from reviewed comparison");
      Require((string)doc.Content.Text==expected && (string)saved.Range["F2"].Value2==note &&
        table.Matches((object)saved.Range["J2:L5"].Value2) && saved.Range["J2:L5"].HasFormula is false &&
        (string)saved.Range["F3"].Value2=="Jahresbericht vorbereitet" &&
        (string)saved.Range["F4"].Value2=="Bereits selbst ausgefüllt","Reopened results differ");
      Signal("verified");
      return 0;
    }
    finally
    {
      if(deck is {} ownDeck && (string)ownDeck.FullName==slides)
      {
        ownDeck.Saved=-1;
        ownDeck.Close();
      }
      try
      {
        if(doc is {} own && (string)own.FullName==report && (string)own.Content.Text==expected && (bool)own.Saved)
          own.Close(0);
      }
      finally
      {
        if(book is {} ownBook && (string)ownBook.FullName==workbook && (bool)ownBook.Saved)ownBook.Close(false);
      }
    }
  }
}
