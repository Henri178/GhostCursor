using GhostCursor;
using System.Diagnostics;
using System.Windows.Automation;
using System.Runtime.InteropServices;
using Native=Interop.UIAutomationClient;

// Invokes only the companion process launched by scripts/ghost-slide-review.js.
// No global clicks, speech capture, clipboard access or real model requests.
internal static class FieldReview
{
  [DllImport("user32.dll")] private static extern uint GetClipboardSequenceNumber();
  internal static void Run(int testPid,OfficeWindow source,OfficeWindow target,object presentation,Action<string,bool> test,
    OfficeFixture suite,string wordFile)
  {
    using var child=Process.GetProcessById(testPid);
    if(child.ProcessName!="GhostCursor" || child.MainWindowHandle==0 ||
       child.StartTime<DateTime.Now.AddMinutes(-3))throw new Exception("Test companion not available");
    dynamic deck=presentation;
    dynamic win=deck.Windows[1];
    dynamic slides=deck.Slides;
    dynamic last=slides.Add(3,12);
    int lastId=last.SlideID;
    dynamic title=last.Shapes.AddTextbox(1,54,75,850,86);
    title.TextFrame.TextRange.Text="Was die Zahlen aussagen";
    title.TextFrame.TextRange.Font.Name="Georgia";
    title.TextFrame.TextRange.Font.Size=34;
    title.TextFrame.TextRange.Font.Color.RGB=0x584C12;
    dynamic body=last.Shapes.AddTextbox(1,54,205,800,195);
    body.TextFrame.TextRange.Text="Die Auswahl enthält sechs Energieträger. Die Werte für 2025 sind vorläufig.";
    body.TextFrame.TextRange.Font.Size=24;
    body.TextFrame.TextRange.Font.Color.RGB=0x331C13;
    var uia=(Native.IUIAutomation2)new Native.CUIAutomation8();
    uia.AutoSetFocus=0;
    if(uia.AutoSetFocus!=0)throw new Exception("Test driver forces focus");
    void Ui(string name,bool invoke=false)
    {
      var deadline=Stopwatch.StartNew();
      // PowerPoint can still be editing the three slides after the usual
      // control timeout. Wait only for this one write, never invoke it twice.
      bool slideResult=!invoke && name=="3 Folien nach Folie 2 eingefügt";
      while(deadline.ElapsedMilliseconds<(slideResult?45000:12000))
      {
        child.Refresh();
        var root=AutomationElement.FromHandle(child.MainWindowHandle);
        if(root.Current.ProcessId!=testPid)throw new Exception("Companion process changed");
        Condition named=new PropertyCondition(AutomationElement.NameProperty,name);
        if(invoke)named=new AndCondition(named,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button));
        var element=root.FindFirst(TreeScope.Descendants,named);
        if(slideResult && element==null)
        {
          foreach(var failure in new[]{"Einfügen gestoppt · Präsentation prüfen",
            "Fenster gewechselt · Präsentation prüfen","Stopp angefordert · Präsentation prüfen · Entwürfe bleiben"})
            if(root.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.NameProperty,failure))!=null)
              throw new Exception(failure);
        }
        if(element!=null && (!invoke || element.Current.IsEnabled))
        {
          if(invoke)
          {
            var button=uia.ElementFromHandle(child.MainWindowHandle).FindFirst(
              Native.TreeScope.TreeScope_Descendants,uia.CreateAndCondition(
                uia.CreatePropertyCondition(Native.UIA_PropertyIds.UIA_NamePropertyId,name),
                uia.CreatePropertyCondition(Native.UIA_PropertyIds.UIA_ControlTypePropertyId,ControlType.Button.Id)));
            if(button==null || button.CurrentProcessId!=testPid)throw new Exception("Unexpected button");
            ((Native.IUIAutomationInvokePattern)button.GetCurrentPattern(Native.UIA_PatternIds.UIA_InvokePatternId)).Invoke();
          }
          if(slideResult)Console.WriteLine("PowerPoint · Rückmeldung nach "+deadline.ElapsedMilliseconds+" ms");
          Console.WriteLine("UI "+name);
          return;
        }
        Thread.Sleep(150);
      }
      var active=OfficeWindow.GetForegroundWindow();
      Console.WriteLine("Foreground: "+(active==source.Handle?"Excel":active==target.Handle?"PowerPoint":active==child.MainWindowHandle?"GhostCursor":"other"));
      var buttons=AutomationElement.FromHandle(child.MainWindowHandle).FindAll(TreeScope.Descendants,
        new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button));
      Console.WriteLine("Controls: "+string.Join(" / ",buttons.Cast<AutomationElement>().Select(x=>x.Current.Name)));
      throw new Exception("Missing control: "+name);
    }
    AutomationElement? FindButton(string name)
    {
      var root=AutomationElement.FromHandle(child.MainWindowHandle);
      if(root.Current.ProcessId!=testPid)throw new Exception("Test window changed");
      return root.FindFirst(TreeScope.Descendants,new AndCondition(
        new PropertyCondition(AutomationElement.NameProperty,name),
        new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button)));
    }
    bool Disabled(string name)=>FindButton(name) is {} button && !button.Current.IsEnabled;
    void Direct(string words)
    {
      if(OfficeWindow.GetForegroundWindow()!=target.Handle)throw new Exception("Wrong foreground");
      Console.WriteLine("LOCAL "+words);
      Console.Out.Flush();
    }
    FieldEnergy.Front(source);
    Ui("Vorschläge aktivieren",true);
    try
    {
      Ui("Beobachtung pausieren");
      FieldEnergy.Front(source);
      if(OfficeWindow.Inspect(source.Handle)?.Capture()?.Data.Count!=6)throw new Exception("Missing Excel selection");
      Ui("Parallel vorbereiten",true);
      Ui("Bericht",true);
      Ui("Textziel prüfen");
      dynamic excel=source.Bind();
      try
      {
        dynamic sheet=excel.ActiveSheet;
        FieldEnergy.Front(source);
        sheet.Range["G5"].Select();
        Thread.Sleep(520);
        Ui("Textziel prüfen",true);
        Ui("Zelle füllen");
        sheet.Range["G6"].Select();
        sheet.Range["G5"].Value2="Redaktion";
        Ui("Zelle füllen",true);
        Ui("Nicht bestätigt · Ziel vor erneutem Versuch prüfen");
        test("Excel-Eingabe im Prüfzeitraum bewahrt",(string)sheet.Range["G5"].Value2=="Redaktion");
        test("Excel-Fenster nach Konflikt aktiv",OfficeWindow.GetForegroundWindow()==source.Handle);
        FieldEnergy.Front(source);
        Console.WriteLine("LOCAL Ghost Excel hier");
        Console.Out.Flush();
        Ui("Zelle füllen");
        sheet.Range["A5:C11"].Select();
        Ui("Zelle füllen",true);
        Ui("Übernommen · Excel · Netzeinspeisung.xlsx · Netzeinspeisung · G6");
        test("Excel-Text über den lokalen Befehlskanal",((string)sheet.Range["G6"].Value2).Contains("Photovoltaik"));
        test("Excel-Fenster nach Einfügung aktiv",OfficeWindow.GetForegroundWindow()==source.Handle);
        FieldEnergy.Front(source);
        Ui("Weitere Auswahl festhalten",true);
        Ui("1 · Excel",true);
        Ui("2 · Excel");
        test("Beide Aufträge getrennt erreichbar",true);
        Ui("Bericht",true);
        FieldEnergy.Front(source);
        sheet.Range["G7"].Select();
        Thread.Sleep(520);
        Ui("Textziel prüfen",true);
        Ui("Ziel parken");
        sheet.Range["F7"].Select();
        Ui("Ziel parken",true);
        Ui("Ziel wieder anzeigen");
        Ui("2 · Excel",true);
        win.Activate();
        FieldEnergy.Front(target);
        Direct("Ghost, zeig mir Auftrag eins.");
        Ui("Ziel wieder anzeigen");
        Direct("Ghost, Auftrag zwei freigeben.");
        Direct("Ghost, Ziel wieder anzeigen.");
        Ui("Nebenbei in Excel");
        test("Abgewiesener Befehl bewahrt die einzige Vormerkung",sheet.Range["G7"].Value2==null);
        Thread.Sleep(520);
        using(var focus=new FieldSlides.Monitor(target.Handle))
        {
          Ui("Nebenbei in Excel",true);
          Ui("Übernommen · Excel · Netzeinspeisung.xlsx · Netzeinspeisung · G7");
          test("Excel-Eintrag beim Arbeiten in PowerPoint",((string)sheet.Range["G7"].Value2).Contains("Photovoltaik"));
          test("PowerPoint bleibt durchgehend vorn",focus.Switches==0 && OfficeWindow.GetForegroundWindow()==target.Handle);
        }
        Direct("Ghost, lieber als Mail.");
        Ui("Textziel prüfen");
        Ui("Tabelle",true);
        Ui("Ziel prüfen · Excel 7 × 3");
        FieldEnergy.Front(source);
        sheet.Range["J5:L11"].Select();
        Thread.Sleep(520);
        Ui("Ziel prüfen · Excel 7 × 3",true);
        Ui("21 Zellen füllen");
        sheet.Range["F8"].Select();
        win.Activate();
        FieldEnergy.Front(target);
        Thread.Sleep(520);
        using(var focus=new FieldSlides.Monitor(target.Handle))
        {
          Ui("Nebenbei in Excel",true);
          Ui("Übernommen · Excel · Netzeinspeisung.xlsx · Netzeinspeisung · J5:L11");
          var original=(object[,])sheet.Range["A5:C11"].Value2;
          var result=(object[,])sheet.Range["J5:L11"].Value2;
          test("21 Excel-Zellen wie in der Vorschau, PowerPoint durchgehend aktiv",
            original.Cast<object>().SequenceEqual(result.Cast<object>()) && sheet.Range["J5:L11"].HasFormula is false &&
            (string)excel.Selection.Address=="$F$8" && focus.Switches==0 && OfficeWindow.GetForegroundWindow()==target.Handle);
        }
        Direct("Ghost, zeig mir Auftrag eins.");
        Ui("Tabelle");
        Ui("Mail",true);
        Ui("Textziel prüfen");
        FieldEnergy.Front(source);
        sheet.Range["J14:L20"].Select();
        Thread.Sleep(520);
        if(OfficeWindow.GetForegroundWindow()!=source.Handle)throw new Exception("Test Excel lost focus");
        Console.WriteLine("LOCAL Ghost, bitte die Tabelle in Excel hier einfügen.");
        Console.Out.Flush();
        Ui("21 Zellen füllen");
        Ui("Verwerfen",true);
        Ui("Einfügen abgebrochen · Entwürfe bleiben");
        test("Tabellenbefehl aus der Mail bleibt bis zur Freigabe schreibfrei",
          ((object[,])sheet.Range["J14:L20"].Value2).Cast<object?>().All(x=>x==null));
        sheet.Range["J23:L29"].Select();
        Console.WriteLine("LOCAL Ghost, Excel-Bereich prüfen.");
        Console.Out.Flush();
        Ui("21 Zellen füllen");
        Ui("Vom anderen Blatt aus");
        Thread.Sleep(520);
        test("Im Zielblatt bleibt die Blattwechsel-Aktion gesperrt",Disabled("Vom anderen Blatt aus"));
        dynamic own=sheet.Parent.Worksheets.Add();
        own.Name="Besprechung";
        own.Range["J23"].Value2="Meine Besprechung";
        own.Range["K25"].Select();
        using(var focus=new FieldSlides.Monitor(source.Handle))
        {
          Thread.Sleep(850);
          test("Im zweiten Blatt ist die direkte Einfügung gesperrt",Disabled("21 Zellen füllen"));
          Ui("Vom anderen Blatt aus",true);
          Ui("Übernommen · Excel · Netzeinspeisung.xlsx · Netzeinspeisung · J23:L29");
          test("Über die Leiste ins inaktive Blatt bei gleicher Zelladresse",
            ((object[,])sheet.Range["J23:L29"].Value2).Cast<object>().SequenceEqual(
              ((object[,])sheet.Range["A5:C11"].Value2).Cast<object>()) &&
            (string)own.Range["J23"].Value2=="Meine Besprechung" && (string)excel.ActiveSheet.Name=="Besprechung" &&
            (string)excel.Selection.Address=="$K$25" && focus.Switches==0);
        }
        sheet.Activate();
        sheet.Range["J32:L38"].Select();
        Console.WriteLine("LOCAL Ghost, Excel-Bereich prüfen.");
        Console.Out.Flush();
        Ui("21 Zellen füllen");
        sheet.Range["F9"].Select();
        dynamic otherBook=excel.Application.Workbooks.Add();
        try
        {
          dynamic pages=otherBook.Worksheets[1];
          pages.Range["J32"].Value2="Eigene Zahlen";
          pages.Range["L38"].Select();
          var other=OfficeWindow.Inspect((nint)(int)excel.Application.Hwnd)!;
          if(other.Pid!=source.Pid || other.Handle==source.Handle)throw new Exception("Test window missing");
          FieldEnergy.Front(other);
          Thread.Sleep(520);
          using var focus=new FieldSlides.Monitor(other.Handle);
          test("Im zweiten Excel-Fenster ist die direkte Einfügung gesperrt",Disabled("21 Zellen füllen"));
          Ui("Nebenbei in Excel",true);
          Ui("Übernommen · Excel · Netzeinspeisung.xlsx · Netzeinspeisung · J32:L38");
          test("Über die Leiste in die zweite Mappe ohne Fensterwechsel",
            ((object[,])sheet.Range["J32:L38"].Value2).Cast<object>().SequenceEqual(
              ((object[,])sheet.Range["A5:C11"].Value2).Cast<object>()) &&
            (string)pages.Range["J32"].Value2=="Eigene Zahlen" && (string)otherBook.Windows[1].Selection.Address=="$L$38" &&
            (string)excel.Selection.Address=="$F$9" && focus.Switches==0 && OfficeWindow.GetForegroundWindow()==other.Handle);
        }
        finally { otherBook.Close(false); }
        win.Activate();
        FieldEnergy.Front(target);
        Direct("Ghost, zeig mir Auftrag eins.");
        Ui("Tabelle");
      }
      finally { Marshal.ReleaseComObject(excel); }
      Ui("Folien",true);
      Ui("Einfügestelle in PowerPoint prüfen");
      win.Activate();
      FieldEnergy.Front(target);
      win.View.GotoSlide(1);
      Thread.Sleep(520);
      using(var direct=new FieldSlides.Monitor(target.Handle))
      {
        Ui("Einfügestelle in PowerPoint prüfen",true);
        Ui("Nach Folie 1 einfügen");
        Thread.Sleep(150);
        var active=OfficeWindow.GetForegroundWindow();
        Console.WriteLine("Review focus: "+(active==target.Handle?"PowerPoint":active==child.MainWindowHandle?"Companion":"other")+" · "+direct.Switches);
        test("Direkte Prüfung ohne Fokuswechsel",direct.Switches==0 && OfficeWindow.GetForegroundWindow()==target.Handle);
      }
      Direct("Ghost Folien abbrechen");
      Ui("Einfügen abgebrochen · Entwürfe bleiben");
      test("Abbruch vor dem Schreiben",(int)slides.Count==3);
      Direct("Ghost Folien nach Folie eins");
      Ui("Nach Folie 1 einfügen");
      Direct("Ghost, doch hinter Folie zwei.");
      Ui("Nach Folie 2 einfügen");
      test("Korrektur bleibt schreibfrei",(int)slides.Count==3);
      win.View.GotoSlide(3);
      body.TextFrame.TextRange.Characters(1,3).Select();
      uint sequence=GetClipboardSequenceNumber();
      using(var watch=new FieldSlides.Monitor(target.Handle))
      {
        Ui("3 Folien einfügen",true);
        Ui("3 Folien nach Folie 2 eingefügt");
        test("Freigabe hinter dem Diagramm",(int)slides.Count==6 && (int)slides[6].SlideID==lastId &&
          ((string)slides[3].Shapes[3].TextFrame.TextRange.Text).Contains("2025"));
        test("Folie und Textauswahl bleiben aktiv",(int)win.View.Slide.SlideID==lastId &&
          (int)win.Selection.Type==3 && (string)win.Selection.TextRange.Text=="Die");
        test("Kein Wechsel von Fenster oder Zwischenablage",watch.Switches==0 && sequence==GetClipboardSequenceNumber());
      }
      Direct("Ghost Folien nach Folie zwei");
      Ui("Nach Folie 2 einfügen");
      slides[2].MoveTo(3);
      Ui("3 Folien einfügen",true);
      Ui("Einfügen gestoppt · Präsentation prüfen");
      test("Verschobenes Ziel löscht die Freigabe",(int)slides.Count==6);
      slides[3].MoveTo(2);
      Direct("Ghost Folien nach Folie zwei");
      Ui("Nach Folie 2 einfügen");
      Direct("Ghost, Ziel parken.");
      Ui("Ziel wieder anzeigen");
      Ui("Tabelle",true);
      Ui("Ziel prüfen · Excel 7 × 3");
      FieldEnergy.Front(source);
      dynamic numbers=source.Bind();
      try
      {
        dynamic output=numbers.ActiveSheet;
        output.Range["J41:L47"].Select();
        Thread.Sleep(520);
        Ui("Ziel prüfen · Excel 7 × 3",true);
        Ui("21 Zellen füllen");
        output.Range["F10"].Select();
        Ui("Ziel parken",true);
        Ui("Excel-Ziel anzeigen");
        Ui("PowerPoint-Ziel anzeigen");
        test("Excel und PowerPoint im selben Auftrag ohne Einfügung geparkt",
          (int)slides.Count==6 && ((object[,])output.Range["J41:L47"].Value2).Cast<object?>().All(x=>x==null));
        Ui("Excel-Ziel verwerfen",true);
        Ui("Ziel wieder anzeigen");
        test("Excel-Ziel separat verworfen · Folien bleiben geparkt",
          (int)slides.Count==6 && output.Range["J41"].Value2==null);
        output.Range["J50:L56"].Select();
        Ui("Ziel prüfen · Excel 7 × 3",true);
        Ui("21 Zellen füllen");
        output.Range["F10"].Select();
        Ui("Ziel parken",true);
        Ui("PowerPoint-Ziel anzeigen");
        Ui("Bericht",true);
        Ui("Textziel prüfen");
        dynamic word=suite.Open("Word");
        dynamic? doc=null;
        try
        {
          word.Visible=true;
          doc=word.Documents.Add();
          doc.Content.Text="Redaktionskonferenz\r\rRückfragen";
          doc.SaveAs2(wordFile,16);
          doc.Paragraphs[2].Range.Select();
          word.Selection.Collapse(1);
          var notes=OfficeWindow.Inspect((nint)(int)doc.ActiveWindow.Hwnd)!;
          FieldEnergy.Front(notes);
          Thread.Sleep(520);
          Ui("Textziel prüfen",true);
          Ui("Absatz ergänzen");
          doc.Paragraphs[3].Range.Select();
          word.Selection.Collapse(1);
          Ui("Ziel parken",true);
          Ui("Word-Ziel anzeigen");
          Ui("Excel-Ziel anzeigen");
          Ui("PowerPoint-Ziel anzeigen");
          test("Alle drei Zielprogramme ohne Schreibzugriff bereit",
            (string)doc.Paragraphs[2].Range.Text=="\r" && (int)slides.Count==6 &&
            ((object[,])output.Range["J50:L56"].Value2).Cast<object?>().All(x=>x==null));
          win.Activate();
          FieldEnergy.Front(target);
          Direct("Ghost, Ziel wieder anzeigen.");
          Ui("Mehrere Ziele · Wähle die passende App");
          Ui("2 · Excel",true);
          Ui("1 · Excel",true);
          Ui("PowerPoint-Ziel anzeigen");
          Ui("Word-Ziel anzeigen");
          // A note added after parking invalidates the whole Excel destination.
          // The other two approvals are still pending in the same job.
          FieldEnergy.Front(source);
          output.Range["K52"].Value2="Meine Notiz";
          output.Range["F10"].Select();
          FieldEnergy.Front(notes);
          word.Selection.TypeText("Bitte prüfen · ");
          using(var focus=new FieldSlides.Monitor(notes.Handle))
          {
            Ui("Excel-Ziel anzeigen",true);
            Ui("Nebenbei in Excel",true);
            Ui("Nicht bestätigt · Ziel vor erneutem Versuch prüfen");
            test("Kollision im geparkten Excel-Bereich · Notiz bleibt allein, Word bleibt vorn",
              FieldEnergy.NoteOnly((object[,])output.Range["J50:L56"].Value2) && focus.Switches==0 &&
              OfficeWindow.GetForegroundWindow()==notes.Handle && (string)doc.Paragraphs[2].Range.Text=="\r" &&
              (string)doc.Paragraphs[3].Range.Text=="Bitte prüfen · Rückfragen\r" && (int)slides.Count==6);
          }
          win.Activate();
          FieldEnergy.Front(target);
          Direct("Ghost, zeig mir Auftrag eins.");
          Ui("PowerPoint-Ziel anzeigen");
          Ui("Word-Ziel anzeigen");
          test("Nur das betroffene Ziel wurde entfernt",FindButton("Excel-Ziel anzeigen")==null);
          Ui("Tabelle",true);
          FieldEnergy.Front(source);
          output.Range["J41:L47"].Select();
          Thread.Sleep(520);
          Ui("Ziel prüfen · Excel 7 × 3",true);
          Ui("21 Zellen füllen");
          output.Range["F10"].Select();
          Ui("Ziel parken",true);
          Ui("PowerPoint-Ziel anzeigen");
          Ui("Word-Ziel anzeigen");
          dynamic agenda=output.Parent.Worksheets["Besprechung"];
          agenda.Activate();
          agenda.Range["K43"].Value2="Budget noch offen";
          agenda.Range["K43"].Select();
          FieldEnergy.Front(notes);
          using(var focus=new FieldSlides.Monitor(notes.Handle))
          {
            Ui("Excel-Ziel anzeigen",true);
            Ui("Nebenbei in Excel",true);
            Ui("Übernommen · Excel · Netzeinspeisung.xlsx · Netzeinspeisung · J41:L47");
            word.Selection.TypeText("Windkraft · ");
            test("Excel aus drei Zielen bei laufender Word-Arbeit",
              ((object[,])output.Range["A5:C11"].Value2).Cast<object>().SequenceEqual(
                ((object[,])output.Range["J41:L47"].Value2).Cast<object>()) &&
              (string)doc.Paragraphs[3].Range.Text=="Bitte prüfen · Windkraft · Rückfragen\r" &&
              (string)doc.Paragraphs[2].Range.Text=="\r" && focus.Switches==0);
            test("Besprechungsblatt in Excel bleibt aktiv, während Word vorn bleibt",
              (string)numbers.ActiveSheet.Name=="Besprechung" && (string)numbers.Selection.Address=="$K$43" &&
              (string)agenda.Range["K43"].Value2=="Budget noch offen" &&
              OfficeWindow.GetForegroundWindow()==notes.Handle && focus.Switches==0);
          }
          win.Activate();
          FieldEnergy.Front(target);
          Direct("Ghost, zeig mir Auftrag zwei.");
          Ui("1 · Excel");
          Direct("Ghost, zeig mir das Word-Ziel von Auftrag eins.");
          Ui("Absatz ergänzen");
          test("Benanntes Word-Ziel aus anderem Auftrag wartet auf Freigabe",
            (string)doc.Paragraphs[2].Range.Text=="\r" && (int)slides.Count==6);
          using(var focus=new FieldSlides.Monitor(target.Handle))
          {
            Ui("Nebenbei in Word",true);
            Ui("Übernommen · Word · Besprechung.docx · Leerer Absatz bei Zeichen 20");
            test("Word aus zwei Zielen bei aktiver Präsentation",
              ((string)doc.Content.Text).Contains("Photovoltaik") && (int)slides.Count==6 && focus.Switches==0);
          }
          doc.Save();
          doc.Close(0);
          doc=null;
          doc=word.Documents.Open(wordFile,false,true,false);
          string result=doc.Content.Text;
          test("Wiedergeöffneter Word-Bericht mit eigener Schlussnotiz",
            result.StartsWith("Redaktionskonferenz\r") && result.Contains("Photovoltaik") &&
            result.EndsWith("Bitte prüfen · Windkraft · Rückfragen\r"));
        }
        finally { if(doc!=null)doc.Close(0); }
        win.Activate();
        FieldEnergy.Front(target);
        Direct("Ghost, zeig mir Auftrag eins.");
        Ui("Ziel wieder anzeigen");
        Direct("Ghost, zeig mir das Excel-Ziel.");
        Ui("Kein Excel-Ziel vorgemerkt");
        test("Fehlendes Excel-Ziel öffnet keine andere Vorschau",
          FindButton("Ziel wieder anzeigen")!=null && FindButton("3 Folien einfügen")==null && (int)slides.Count==6);
      }
      finally { Marshal.ReleaseComObject(numbers); }
      Ui("2 · Excel",true);
      Ui("1 · Excel",true);
      Ui("Ziel wieder anzeigen",true);
      Ui("Nach Folie 2 einfügen");
      FieldEnergy.Front(source);
      Thread.Sleep(520);
      using(var watch=new FieldSlides.Monitor(source.Handle))
      {
        test("Bei aktivem Excel ist die direkte Folien-Einfügung gesperrt",Disabled("3 Folien einfügen"));
        Ui("Nebenbei in PowerPoint",true);
        Ui("3 Folien nach Folie 2 eingefügt");
        test("Geparkte Folien nach Auftragswechsel im Hintergrund",(int)slides.Count==9 &&
          (int)slides[9].SlideID==lastId && watch.Switches==0 && OfficeWindow.GetForegroundWindow()==source.Handle);
      }
    }
    finally
    {
      try { Ui("Beobachtung pausieren",true); }
      finally
      {
        // Release the companion's Office references before the fixture waits for Excel to quit.
        Console.WriteLine("CLOSE COMPANION");
        Console.Out.Flush();
        if(!child.WaitForExit(10000))throw new Exception("Test companion did not exit");
      }
    }
  }
}
