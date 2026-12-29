using GhostCursor;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

internal static class FieldParallel
{
  [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint hwnd,out int pid);
  internal static int Run(string directory,bool online)=>OfficeFixture.Verify(owner=>Run(owner,directory,online));
  private static int Run(OfficeFixture owner,string directory,bool online)
  {
    if(Directory.Exists(directory) || Process.GetProcessesByName("WINWORD").Length>0 ||
       Process.GetProcessesByName("POWERPNT").Length>0) throw new InvalidOperationException("Test environment busy");
    Directory.CreateDirectory(directory);
    string FileAt(string name)=>Path.GetFullPath(Path.Combine(directory,name));
    void Check(bool ok,string title)
    {
      Console.WriteLine((ok?"OK ":"FAIL ")+title);
      if(!ok)throw new Exception(title);
    }
    void Reject(Action action,string title)
    {
      try { action(); }
      catch(InvalidOperationException) { Check(true,title);return; }
      throw new Exception(title);
    }
    var previous=Process.GetProcessesByName("EXCEL").Select(p=>p.Id).ToHashSet();
    dynamic excel=owner.Open("Excel");
    GetWindowThreadProcessId((nint)(int)excel.Hwnd,out int pid);
    Check(pid!=0 && !previous.Contains(pid) && (int)excel.Workbooks.Count==0,"Eigene Excel-Instanz");
    dynamic? book=null,word=null,doc=null,ppt=null,deck=null;
    try
    {
      book=excel.Workbooks.Add();
      dynamic sheet=book.Worksheets[1];
      sheet.Range["A1:C4"].Value2=new object[,]{{"Testpark","2024 · MWh","2025 · MWh"},
        {"Nord",30,44},{"Süd",52,48},{"West",17,20}};
      sheet.Range["A:C"].ColumnWidth=20;
      book.SaveAs(FileAt("Testpark.xlsx"),51);
      excel.Visible=true;
      sheet.Range["A1:C4"].Select();
      var xl=OfficeWindow.Inspect((nint)(int)excel.Hwnd)!;
      Check(xl.Pid==pid,"Excel-Fenster gebunden");
      var input=WorkInput.FromOffice(xl.Capture()!.Data,Design.Default)!;
      var research=online?Literature.Search("wind power Germany",default):null;
      var plan=ParallelPlan.Prepare(input,default);
      Check(plan.Items.Any(x=>x.Kind==TaskKind.Brief),"Word-Bericht zur Excel-Auswahl");
      var sourceReport=plan.Items.Single(x=>x.Kind==TaskKind.Brief);
      var sourceMail=plan.Items.Single(x=>x.Kind==TaskKind.Reply);
      plan.Choose(sourceReport);
      plan.Revise(sourceReport.Body+"\n\nFür die Jahresrunde bitte die Abweichung im Süden prüfen.");
      plan.Choose(sourceMail);
      plan.Revise("Bitte prüft die Messwerte für Nord bis Freitag.\n\n"+sourceMail.Body);
      var mail=plan.ForExport;
      var draftFile=new TextReview(new DraftFile(FileAt("Entwurf.eml")),mail.Body,Environment.TickCount64+120000);
      Check(draftFile.Claim(),"Empfängerloser Mailentwurf aus Jahresvergleich");
      draftFile.Commit(()=>true);
      var parts=File.ReadAllText(FileAt("Entwurf.eml")).Split("\r\n\r\n",2);
      Check(!parts[0].Contains("To:") && !parts[0].Contains("Cc:") &&
        System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(parts[1])).ReplaceLineEndings("\n")==mail.Body &&
        mail.Body.StartsWith("Bitte prüft die Messwerte") && !sourceMail.Body.StartsWith("Bitte prüft die Messwerte"),
        "Bearbeiteter Mailtext nach erneutem Lesen, ohne Empfänger");
      plan.Follow(Tool.Word);
      var report=plan.ForExport.Body;
      Check(report.EndsWith("Abweichung im Süden prüfen.") && !sourceReport.Body.Contains("Jahresrunde") &&
        !report.Contains("bis Freitag") && !mail.Body.Contains("Jahresrunde"),
        "Berichtsänderung nach Wechsel, getrennt von der Mail");
      var textFile=new TextReview(new EditorFile(FileAt("GhostCursor - Vergleich.txt")),report,Environment.TickCount64+120000);
      Check(textFile.Claim(),"Freigabe zum lokalen Export des bearbeiteten Berichts");
      textFile.Commit(()=>true);
      Check(File.ReadAllText(FileAt("GhostCursor - Vergleich.txt"))==report,"Editor-Export der sichtbaren Überarbeitung");
      Check(report.Contains("Nord") && report.Contains("+14,0"),"Jahresvergleich im Bericht");
      var table=ExcelTable.Prepare(input.Data!);
      sheet.Range["L2:M7"].Select();
      Reject(()=>OfficeText.Capture(xl,table),"Gleiche Zellanzahl, falsches Rechteck");
      sheet.Range["L2:N5"].Select();
      Reject(()=>OfficeText.Capture(xl),"Mehrere Zellen sind kein Textziel");
      var rectangle=OfficeText.Capture(xl,table);
      sheet.Range["N5:O6"].Select();
      Reject(()=>rectangle.Insert(table.Body,()=>true),"Teilüberschneidung mit aktiver Auswahl");
      sheet.Range["F3"].Select();
      sheet.Range["M4"].Value2="Meine Korrektur";
      Reject(()=>rectangle.Insert(table.Body,()=>true),"Eigene Änderung stoppt die ganze Tabelle");
      Check((string)sheet.Range["M4"].Value2=="Meine Korrektur" && sheet.Range["L2"].Value2==null &&
         sheet.Range["N5"].Value2==null,"Keine Teilkopie neben der Korrektur");
      dynamic middle=sheet.Range["M4"];
      middle.Formula="=\"\"";
      Reject(()=>rectangle.Insert(table.Body,()=>true),"Unsichtbare Formel inmitten der Tabelle");
      middle.ClearContents();
      middle.EntireRow.Hidden=true;
      Check((bool)middle.EntireRow.Hidden,"Testzeile ist ausgeblendet");
      Reject(()=>rectangle.Insert(table.Body,()=>true),"Einzelne ausgeblendete Zeile im Ziel");
      middle.EntireRow.Hidden=false;
      middle.EntireColumn.Hidden=true;
      Reject(()=>rectangle.Insert(table.Body,()=>true),"Einzelne ausgeblendete Spalte im Ziel");
      middle.EntireColumn.Hidden=false;
      middle.AddComment("Bitte freihalten");
      Reject(()=>rectangle.Insert(table.Body,()=>true),"Notiz im Inneren des Zielbereichs");
      middle.Comment.Delete();
      middle.Validation.Add(0);
      Reject(()=>rectangle.Insert(table.Body,()=>true),"Datenregel im Inneren des Zielbereichs");
      middle.Validation.Delete();
      middle.NumberFormat="@";
      Reject(()=>rectangle.Insert(table.Body,()=>true),"Abweichendes Zellformat vor dem Schreiben");
      middle.ClearFormats();
      Reject(()=>rectangle.Insert(table.Body+"!",()=>true),"Vorschau der Tabelle muss exakt stimmen");
      Check(sheet.Range["L2"].Value2==null && sheet.Range["N5"].Value2==null && middle.Value2==null,
        "Abgewiesene Schreibversuche hinterlassen keine Teilkopie");
      rectangle.Insert(table.Body,()=>true);
      Check(table.Matches((object)sheet.Range["L2:N5"].Value2) && (string)excel.Selection.Address=="$F$3",
        "Rechteck in einem Schritt mit erhaltener Excel-Auswahl");
      var rate=ExcelTable.Prepare(new(["001","Süd"],["2025"],new double[,]{{.174},{-.21}},false,true,"A1:B3"));
      sheet.Range["L8:M10"].Select();
      Reject(()=>OfficeText.Capture(xl,rate),"Prozentdaten brauchen ein passendes Zahlenformat");
      string rateFormat="0"+(string)excel.DecimalSeparator+"0%";
      sheet.Range["M9:M10"].NumberFormatLocal=rateFormat;
      var percent=OfficeText.Capture(xl,rate);
      sheet.Range["F3"].Select();
      percent.Insert(rate.Body,()=>true);
      sheet.Range["E2"].Select();
      var cell=OfficeText.Capture(xl);
      sheet.Range["F3"].Select();
      Reject(()=>cell.Insert(report,()=>false),"Abbruch vor dem Schreiben");
      sheet.Range["E2"].Value2="Meine Eingabe";
      Reject(()=>cell.Insert(report,()=>true),"Belegte Zelle gesperrt");
      sheet.Range["E3"].Formula="=\"\"";
      sheet.Range["E3"].Select();
      Reject(()=>OfficeText.Capture(xl),"Formel mit leerem Ergebnis gesperrt");
      sheet.Range["E4"].Select();
      var free=OfficeText.Capture(xl);
      Reject(()=>free.Insert(report,()=>true),"Aktive Zelle gesperrt");
      sheet.Range["F3"].Select();
      book.Worksheets.Add();
      Reject(()=>free.Insert(report,()=>true),"Anderes Blatt gesperrt");
      sheet.Select(false);
      Check((int)excel.ActiveWindow.SelectedSheets.Count==2,"Blattgruppe aktiv");
      Reject(()=>free.Insert(report,()=>true),"Gruppierte Blätter gesperrt");
      sheet.Select(true);
      sheet.Range["F3"].Select();
      sheet.Range["E4"].EntireRow.Hidden=true;
      Reject(()=>free.Insert(report,()=>true),"Verdeckte Zeile gesperrt");
      sheet.Range["E4"].EntireRow.Hidden=false;
      sheet.Protect();
      Reject(()=>free.Insert(report,()=>true),"Blattschutz berücksichtigt");
      sheet.Unprotect();
      Reject(()=>free.Insert("=SUM(10,20)",()=>true),"Formeleingabe gesperrt");
      free.Insert(report,()=>true);
      Check((string)excel.Selection.Address=="$F$3","Excel-Auswahl erhalten");
      book.Save();
      book.Close(false);book=null;
      book=excel.Workbooks.Open(FileAt("Testpark.xlsx"));
      sheet=book.Worksheets[2];
      Check(table.Matches((object)sheet.Range["L2:N5"].Value2) && sheet.Range["L2:N5"].HasFormula is false,
        "Alle zwölf Zellen als Text und Zahlen nach erneutem Öffnen");
      Check(rate.Matches((object)sheet.Range["L8:M10"].Value2) && (string)sheet.Range["M9:M10"].NumberFormatLocal==rateFormat &&
        ((string)sheet.Range["M9"].Text).Contains("17"+(string)excel.DecimalSeparator+"4"),
        "Führende Nullen, Jahresüberschrift und negative Prozente nach erneutem Öffnen");
      Check((string)sheet.Range["E2"].Value2=="Meine Eingabe" && (bool)sheet.Range["E3"].HasFormula &&
        (string)sheet.Range["E4"].Value2==report,"Excel nach erneutem Öffnen");
      // Reopen the test workbook only once the Word review is ready.
      // This separates application startup from the monitored edit.
      book.Close(false);book=null;
      excel.Visible=false;
      word=owner.Open("Word");
      if((int)word.Documents.Count!=0)throw new Exception("Word busy");
      doc=word.Documents.Add();
      var appointmentDay=DateTime.Today.AddDays(3);
      string appointment=$"Projekt Testpark · Abstimmung am {appointmentDay:dd.MM.yyyy} von 9 bis 11 Uhr.";
      string reviewNote=$"Auswertung am {appointmentDay:dd.MM.yyyy} um 14.15 Uhr für anderthalb Stunden.";
      string conflict=$"Nebenbesprechung am {appointmentDay:dd.MM.yyyy} von 9 bis 11 Uhr für eine Stunde.";
      string calendarNotes=appointment+"\r"+reviewNote+"\r"+conflict+"\rEigene Rückfrage";
      doc.Content.Text=calendarNotes;
      doc.SaveAs2(FileAt("Abstimmung.docx"),16);
      doc.Close(0);doc=null;
      doc=word.Documents.Open(FileAt("Abstimmung.docx"),false,true);
      nint meetingHandle=(nint)(int)doc.ActiveWindow.Hwnd;
      GetWindowThreadProcessId(meetingHandle,out int wordPid);
      using var wordProcess=Process.GetProcessById(wordPid);
      Check(wordProcess.ProcessName=="WINWORD" && (string)doc.FullName==FileAt("Abstimmung.docx"),
        "Erneut geöffnetes Word-Testdokument für den Terminvorschlag");
      var meetingSource=new Surface(meetingHandle,wordPid,wordProcess.StartTime.Ticks,Tool.Word);
      Draft? FromParagraph(int index)
      {
        string text=((string)doc.Paragraphs[index].Range.Text).TrimEnd('\r');
        return Drafts.Build(new Sample(meetingSource,text),DateTime.Now,null)
          .SingleOrDefault(d=>d.Kind==TaskKind.Calendar);
      }
      var calendar=FromParagraph(1)??throw new Exception("Meeting not found");
      Check(calendar.Meeting is {Minutes:120} slot && slot.Start==appointmentDay.AddHours(9) &&
        slot.End==appointmentDay.AddHours(11),"Word-Notiz mit gemeinsamem Uhr-Zusatz als Zeitspanne");
      var second=FromParagraph(2)??throw new Exception("Duration not found");
      Check(second.Meeting is {Minutes:90} other && other.Start==appointmentDay.AddHours(14).AddMinutes(15) &&
        other.End==appointmentDay.AddHours(15).AddMinutes(45),"Anderthalb Stunden aus dem zweiten Word-Absatz");
      Check(FromParagraph(3)==null,"Widersprüchliche Dauer im dritten Word-Absatz unterdrückt den Termin");
      bool Unchanged()=>(string)doc.FullName==FileAt("Abstimmung.docx") && (string)doc.Content.Text==calendarNotes+"\r";
      DraftExport.Save(FileAt("Abstimmung.ics"),calendar,true,Unchanged);
      DraftExport.Save(FileAt("Auswertung.ics"),second,true,Unchanged);
      string ics=File.ReadAllText(FileAt("Abstimmung.ics"));
      Check(ics.Contains("STATUS:TENTATIVE\r\n") && !ics.Contains("ATTENDEE") && !ics.Contains("Rückfrage") &&
        !ics.Contains("Testpark"),"Kalenderdatei ohne Teilnehmer oder Text des Quelldokuments");
      doc.Close(0);doc=null;
      doc=word.Documents.Add();
      doc.Content.Text="Testpark\r\rMeine Notizen";
      doc.SaveAs2(FileAt("Bericht.docx"),16);
      word.Visible=true;
      doc.Paragraphs[2].Range.Select();
      word.Selection.Collapse(1);
      var win=OfficeWindow.Inspect((nint)(int)doc.ActiveWindow.Hwnd)!;
      var paragraph=OfficeText.Capture(win);
      Reject(()=>paragraph.Insert(report,()=>true),"Aktiver Absatz gesperrt");
      doc.Range(0,0).InsertBefore("Projekt ");
      doc.Paragraphs[3].Range.Select();
      word.Selection.Collapse(1);
      word.Selection.TypeText("Weiterarbeiten · ");
      var review=new TextReview(paragraph,report,Environment.TickCount64+120000);
      Check(review.Claim() && !review.Claim(),"Einmalige Word-Freigabe");
      // Keep Word's live range on this STA. A second STA edits our Excel
      // workbook while the reviewed Word operation is in progress.
      book=excel.Workbooks.Open(FileAt("Testpark.xlsx"));
      sheet=book.Worksheets[2];
      excel.Visible=true;
      book.Activate();
      var front=OfficeWindow.Inspect((nint)(int)excel.Hwnd)!;
      Check(front.Pid==pid,"Arbeitsmappe weiter in Testinstanz");
      // Wait until Excel has finished activating its reopened workbook.
      Thread.Sleep(1500);
      FieldEnergy.Front(front);
      Check(OfficeWindow.GetForegroundWindow()==front.Handle && (bool)excel.Ready && (string)excel.ActiveWorkbook.FullName==FileAt("Testpark.xlsx"),
        "Testmappe aktiv und bearbeitbar");
      var companion=ForegroundPartner.Capture(front.Handle) ?? throw new Exception("Test-Excel nicht als Vordergrund erkannt");
      Check(companion.Office==front && companion.Allows("WINWORD") && !companion.Allows("EXCEL"),
        "Aktives Excel erlaubt nur das andere Office-Ziel");
      using(var monitor=new FieldSlides.Monitor(front.Handle))
      using(var started=new ManualResetEventSlim())
      using(var entered=new ManualResetEventSlim())
      {
        Exception? error=null;
        string expected=FileAt("Testpark.xlsx");
        var editor=new Thread(()=>
        {
          try
          {
            if(!started.Wait(10000))throw new TimeoutException();
            dynamic view=front.Bind();
            try
            {
              for(int i=1;i<=5;i++)
              {
                dynamic active=view.ActiveSheet;
                if((string)active.Parent.FullName!=expected || OfficeWindow.GetForegroundWindow()!=front.Handle ||
                   active.Range["G"+i].Value2!=null)throw new InvalidOperationException();
                active.Range["G"+i].Value2="Bearbeitung "+i;
                entered.Set();
              }
            }
            finally { Marshal.ReleaseComObject(view); }
          }
          catch(Exception ex) { error=ex;entered.Set(); }
        });
        editor.SetApartmentState(ApartmentState.STA);
        editor.Start();
        bool Focused()
        {
          started.Set();
          return entered.Wait(10000) && error==null && OfficeWindow.GetForegroundWindow()==front.Handle &&
            OfficeWindow.Inspect(front.Handle)==front;
        }
        try { Check(review.CommitBeside(companion,Focused),"Geprüfter Word-Eintrag bei aktivem Excel"); }
        catch when(error!=null) { throw new InvalidOperationException("Parallele Eingabe abgebrochen",error); }
        finally { if(!editor.Join(10000))throw new TimeoutException(); }
        if(error!=null)throw error;
        var current=OfficeWindow.GetForegroundWindow();
        Console.WriteLine("Fokuswechsel "+monitor.Switches+" · Ende "+(current==front.Handle?"Test-Excel":current==win.Handle?"Test-Word":"anderes Fenster"));
        Check(monitor.Switches==0 && current==front.Handle,
          "Word-Bericht ohne Wechsel aus Excel");
        Check(Enumerable.Range(1,5).All(i=>(string)sheet.Range["G"+i].Value2=="Bearbeitung "+i),
          "Parallele Eingaben in Excel erhalten");
      }
      book.Save();
      book.Close(false);book=null;
      book=excel.Workbooks.Open(FileAt("Testpark.xlsx"));
      Check((string)book.Worksheets[2].Range["G5"].Value2=="Bearbeitung 5","Excel-Bearbeitung nach erneutem Öffnen");
      word.Selection.TypeText("Fortsetzung ");
      Check(((string)doc.Content.Text).Contains("Weiterarbeiten · Fortsetzung Meine Notizen"),"Word-Cursor erhalten");
      Reject(()=>paragraph.Insert(report,()=>true),"Ausgefüllter Absatz gesperrt");
      doc.Save();
      doc.Close(0);doc=null;
      doc=word.Documents.Open(FileAt("Bericht.docx"));
      Check(((string)doc.Content.Text).ReplaceLineEndings("\n").Contains("Projekt Testpark\n"+report+"\nWeiterarbeiten"),
        "Mitgewanderter Absatz nach erneutem Öffnen");
      ppt=owner.Open("PowerPoint");
      if((int)ppt.Presentations.Count!=0)throw new Exception("PowerPoint busy");
      deck=ppt.Presentations.Add(-1);
      for(int i=1;i<=3;i++)deck.Slides.Add(i,12);
      deck.SlideMaster.Background.Fill.Solid();
      deck.SlideMaster.Background.Fill.ForeColor.RGB=0x382315;
      deck.Windows[1].View.GotoSlide(3);
      var power=OfficeWindow.Inspect(Process.GetProcessesByName("POWERPNT").Single().MainWindowHandle)!;
      var placement=new SlidePlacement();
      var draft=SlideReview.Prepare(plan);
      var first=placement.Reset();
      var before=placement.Show(first,SlideAnchor.Capture(power,1),draft,Design.Default)!;
      var id=placement.Reset();
      var after=placement.Show(id,SlideAnchor.Capture(power,2),draft,Design.Default)!;
      Check(!placement.Claim(first,before) && placement.Claim(id,after),"Neues Folienziel verdrängt altes");
      var excelPartner=OfficeWindow.Inspect((nint)(int)excel.Hwnd)!;
      if(excelPartner.Pid!=pid || (string)excel.ActiveWorkbook.FullName!=FileAt("Testpark.xlsx"))
        throw new InvalidOperationException();
      FieldEnergy.Front(excelPartner);
      var beside=ForegroundPartner.Capture(excelPartner.Handle)??throw new InvalidOperationException();
      Check(beside.Current("POWERPNT"),"Aktives Test-Excel unterstützt das geprüfte PowerPoint-Ziel");
      int preserved=(int)deck.Windows[1].View.Slide.SlideID;
      var selected=(string)excel.Selection.Address;
      string activeSheet=(string)excel.ActiveSheet.Name;
      using(var focus=new FieldSlides.Monitor(excelPartner.Handle))
      {
        int edits=0;
        // Interleave distinct edits in the active workbook once each slide
        // exists. All changes must land before the following slide starts.
        bool Continue()
        {
          if(!beside.Current("POWERPNT") || (string)excel.ActiveWorkbook.FullName!=FileAt("Testpark.xlsx") ||
             (string)excel.ActiveSheet.Name!=activeSheet || (string)excel.Selection.Address!=selected)return false;
          if((int)deck.Slides.Count==4+edits && edits<3)
          {
            dynamic cell=excel.ActiveSheet.Range["J"+(edits+1)];
            if(cell.Value2!=null || cell.HasFormula is not false)return false;
            cell.Value2="Notiz zu Folie "+(++edits);
          }
          return true;
        }
        Check(placement.InsertBeside(id,after,beside,Continue),"Drei Folien bei laufender Arbeit in Excel");
        Thread.Sleep(150);
        Check(focus.Switches==0 && beside.Current("POWERPNT") && (string)excel.Selection.Address==selected &&
          (int)deck.Windows[1].View.Slide.SlideID==preserved,"Excel-Fokus, Auswahl und ursprüngliche PowerPoint-Folie erhalten");
        Check(edits==3 && Enumerable.Range(1,3).All(i=>(string)excel.ActiveSheet.Range["J"+i].Value2=="Notiz zu Folie "+i),
          "Drei Excel-Notizen zwischen den einzelnen Folien erhalten");
      }
      Reject(()=>placement.InsertBeside(id,after,beside,()=>true),"Hintergrundfreigabe der Präsentation nur einmal nutzbar");
      book.Save();
      deck.SaveAs(FileAt("Testpark.pptx"));
      deck.Close();deck=null;
      deck=ppt.Presentations.Open(FileAt("Testpark.pptx"),-1,0,0);
      Check((int)deck.Slides.Count==6,"Folienzahl nach erneutem Öffnen");
      for(int i=0;i<draft.Pages!.Length;i++)
      {
        dynamic slide=deck.Slides[i+3];
        slide.Export(FileAt($"Seite-{i}.png"),"PNG",1200,675);
        var page=draft.Pages[i];
        Check((int)slide.Background.Fill.ForeColor.RGB==0x382315 &&
          (int)slide.Shapes[3].TextFrame.TextRange.Font.Color.RGB==0xFFFFFF,"Dunkler Master und heller Titel "+i);
        Check((string)slide.Shapes[3].TextFrame.TextRange.Text==page.Heading &&
          (string)slide.Shapes[3].TextFrame.TextRange.Font.Name==(string)slide.Design.SlideMaster.Theme.ThemeFontScheme.MajorFont(1).Name,
          "Titel und Masterschrift "+i);
        for(int p=0;p<page.Points.Length;p++)
        {
          dynamic shape=page.Plot==null?slide.Shapes[5+p*2]:
            slide.Shapes[p==page.Points.Length-1?"GC Grundlage":"GC Befund "+(p+1)];
          string actual=(string)shape.TextFrame.TextRange.Text;
          if(page.Plot!=null && p<page.Plot.Findings.Length)
            actual=(string)slide.Shapes["GC Hinweis "+(p+1)].TextFrame.TextRange.Text+page.Plot.Findings[p].Join+actual;
          Check(actual==page.Points[p] &&
            (float)shape.TextFrame.TextRange.BoundHeight<=(float)shape.Height+1 &&
            (float)shape.TextFrame.TextRange.BoundWidth<=(float)shape.Width+1,"Text und Platz "+i+"."+p);
        }
        Check(page.Plot?.Rows.Length==3 && (string)slide.Shapes["GC Zeile 3"].TextFrame.TextRange.Text=="West" &&
          (string)slide.Shapes["GC Wert 3"].TextFrame.TextRange.Text==new[]{"+3,0 MWh","17","20"}[i],
          "Der dritte Messwert ist einzeln bearbeitbar "+i);
      }
      // Check the independently started request last. A temporary outage
      // still fails this live test but cannot suppress the Office checks.
      var result=research==null?LiteratureChecks.Example():research.GetAwaiter().GetResult();
      if(research!=null)
      {
        Check(result.Body.Contains("https://pubmed.ncbi.nlm.nih.gov/") && result.Body.Contains("https://europepmc.org/article/MED/"),"Öffentliche Recherche mit Fundstellen");
        File.WriteAllText(FileAt("Recherche.txt"),result.Body);
      }
      plan.AddSources(result);
      Check(plan.ForExport.Body==report,"Die eintreffende Recherche ersetzt die eigene Fassung nicht");
      plan.Choose(result);
      var chosen=plan.TextFor(Tool.Word);
      Check(ReferenceEquals(chosen,result) && !plan.CanAsk && !plan.CanRevise,"Word übernimmt die gewählten Fundstellen");
      string beforeEvidence=doc.Content.Text;
      const string note="Eigene Schlussnotiz";
      int end=(int)doc.Content.End-1;
      doc.Range(end,end).InsertAfter("\r\r"+note);
      word.Visible=true;
      doc.Activate();
      doc.Paragraphs[(int)doc.Paragraphs.Count-1].Range.Select();
      word.Selection.Collapse(1);
      var reportWindow=OfficeWindow.Inspect((nint)(int)doc.ActiveWindow.Hwnd)!;
      var evidence=new TextReview(OfficeText.Capture(reportWindow),plan.Output(chosen).Body,Environment.TickCount64+120000);
      doc.Paragraphs[(int)doc.Paragraphs.Count].Range.Select();
      word.Selection.Collapse(1);
      word.Selection.TypeText("Bitte prüfen · ");
      book.Activate();
      var workspace=OfficeWindow.Inspect((nint)(int)excel.Hwnd)!;
      if(workspace.Pid!=pid || (string)excel.ActiveWorkbook.FullName!=FileAt("Testpark.xlsx"))throw new InvalidOperationException();
      FieldEnergy.Front(workspace);
      var active=ForegroundPartner.Capture(workspace.Handle)??throw new InvalidOperationException();
      using(var focus=new FieldSlides.Monitor(workspace.Handle))
      {
        Check(evidence.Claim() && evidence.CommitBeside(active,()=>plan.Current==chosen) && focus.Switches==0,
          "Fundstellen in Word bei aktivem Excel ohne Fokuswechsel");
      }
      doc.Save();
      doc.Close(0);doc=null;
      doc=word.Documents.Open(FileAt("Bericht.docx"),false,true);
      string expectedText=beforeEvidence+result.Body.ReplaceLineEndings("\r")+"\rBitte prüfen · "+note+"\r";
      Check((string)doc.Content.Text==expectedText && (int)doc.Fields.Count==0,
        "Gespeicherter Bericht mit genau einem unveränderten Quellenblock und eigener Schlussnotiz");
    }
    catch(Exception ex)
    {
      Console.Error.WriteLine("Office-Prüfung gestoppt: "+ex.GetType().Name+" · "+ex.Message);
      throw;
    }
    finally
    {
      try { if(deck!=null){deck.Saved=-1;deck.Close();} }
      finally
      {
        try { if(doc!=null)doc.Close(0); }
        finally { if(book!=null)book.Close(false); }
      }
    }
    return 0;
  }
}
