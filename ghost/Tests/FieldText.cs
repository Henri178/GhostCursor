using GhostCursor;
using System.IO;

internal static class FieldText
{
  // Exercise late changes on our own Office documents. The callback runs
  // on the owning STA, without a keyboard driver or a timing dependency.
  internal static int Run(string directory)=>OfficeFixture.Verify(owner=>
  {
    if(Directory.Exists(directory))throw new IOException("Testordner bereits vorhanden");
    Directory.CreateDirectory(directory);
    string FileAt(string name)=>Path.GetFullPath(Path.Combine(directory,name));
    var failures=new List<string>();
    void Check(bool ok,string label)
    {
      Console.WriteLine((ok?"OK ":"FAIL ")+label);
      if(!ok)failures.Add(label);
    }
    bool Refused(Action insert)
    {
      try {insert();return false;}
      catch(InvalidOperationException){return true;}
    }
    const string report="Standort Nord · Rückfrage bis Freitag";
    void Late(OfficeText target,Action change,Func<bool> preserved,string label,int boundary=3)
    {
      int checks=0;
      bool refused=Refused(()=>target.Insert(report,()=>
      {
        if(++checks==boundary)change();
        return true;
      }));
      Check(checks>=boundary && refused && preserved(),label);
    }

    dynamic excel=owner.Open("Excel");
    if((int)excel.Workbooks.Count!=0)throw new InvalidOperationException();
    dynamic? book=excel.Workbooks.Add();
    try
    {
      dynamic sheet=book.Worksheets[1];
      sheet.Range["A1:B4"].Value2=new object[,]{{"Ort","Offene Vorgänge"},{"Nord",2},{"West",4},{"Süd",5}};
      sheet.Range["C1"].Value2="Bearbeitung";
      sheet.Range["A:C"].ColumnWidth=42;
      book.SaveAs(FileAt("Prüfliste.xlsx"),51);
      excel.Visible=true;
      var xl=OfficeWindow.Inspect((nint)(int)excel.Hwnd)!;
      OfficeText Prepare(string address)
      {
        sheet.Range[address].Select();
        var target=OfficeText.Capture(xl);
        sheet.Range["B3"].Select();
        return target;
      }
      var constrained=Prepare("C2");
      sheet.Range["C2"].Validation.Add(1,1,1,1,10);
      sheet.Range["C2"].Select();
      Check(Refused(()=>OfficeText.Capture(xl)),"Zahlenregel sperrt die Vorschau");
      sheet.Range["B3"].Select();
      Check(Refused(()=>constrained.Insert(report,()=>true)) && sheet.Range["C2"].Value2==null,
        "Nachträglich gesetzte Excel-Regel verhindert Freitext");
      Late(Prepare("C3"),()=>sheet.Range["C3"].Select(),
        ()=>sheet.Range["C3"].Value2==null && (string)excel.Selection.Address=="$C$3",
        "Rückkehr zur Zielzelle kurz vor dem Schreiben");
      Late(Prepare("C4"),()=>sheet.Range["C4"].Value2="Selbst eingetragen",
        ()=>(string)sheet.Range["C4"].Value2=="Selbst eingetragen","Letzte Excel-Eingabe im Ziel bleibt erhalten");
      Late(Prepare("C5"),()=>sheet.Range["C5"].Formula="=\"\"",
        ()=>(bool)sheet.Range["C5"].HasFormula,"Leere Formel im letzten Prüfschritt bleibt erhalten");
      Late(Prepare("C6"),()=>sheet.Range["C6"].AddComment("Zahl fehlt noch"),
        ()=>sheet.Range["C6"].Value2==null && sheet.Range["C6"].Comment!=null,"Neue Excel-Notiz sperrt das Ziel");
      Late(Prepare("C7"),()=>sheet.Range["C7"].Validation.Add(1,1,1,1,10),
        ()=>sheet.Range["C7"].Value2==null,"Neue Eingaberegel im letzten Prüfschritt");
      Late(Prepare("C9"),()=>sheet.Range["C9"].Validation.Add(1,1,1,1,10),
        ()=>sheet.Range["C9"].Value2==null,"Excel-Regel direkt an der Schreibgrenze",4);
      Late(Prepare("C10"),()=>sheet.Range["C10"].Value2="Meine Fassung",
        ()=>(string)sheet.Range["C10"].Value2=="Meine Fassung","Excel-Text direkt an der Schreibgrenze",4);
      Late(Prepare("C11"),()=>sheet.Range["C11"].AddCommentThreaded("Noch offen"),
        ()=>sheet.Range["C11"].Value2==null && sheet.Range["C11"].CommentThreaded!=null,
        "Neuer Excel-Kommentar sperrt auch eine einzelne Zelle",4);
      var stopped=new TextReview(Prepare("C12"),report,Environment.TickCount64+120000);
      int finalChecks=0;
      Check(stopped.Claim() && Refused(()=>stopped.Commit(()=>++finalChecks<6)) &&
        finalChecks==6 && sheet.Range["C12"].Value2==null && !stopped.Claim(),
        "Stopp direkt vor der Übergabe lässt die Einzelzelle leer");
      var lateCell=new TextReview(Prepare("C13"),report,Environment.TickCount64+120000);
      var slot=new SlidePlacement();
      var write=new OfficeWriteState(slot,slot.Reset(),null);
      int finalCell=0;
      Check(lateCell.Claim() && Refused(()=>lateCell.Commit(()=>
      {
        if(++finalCell==6)sheet.Range["C13"].Value2="Meine Zahl";
        return true;
      },write)) && finalCell>=6 && (string)sheet.Range["C13"].Value2=="Meine Zahl" && !lateCell.Claim(),
        "Eingabe während der letzten Fensterprüfung bleibt allein in der Zelle");
      var lastStop=new TextReview(Prepare("D13"),report,Environment.TickCount64+120000);
      int finalStop=0;
      Check(lastStop.Claim() && Refused(()=>lastStop.Commit(()=>
      {
        bool active=write.Active;
        if(++finalStop==6)slot.Reset();
        return active;
      },write)) && finalStop==6 && sheet.Range["D13"].Value2==null && !lastStop.Claim(),
        "Stopp während der Fensterprüfung bleibt bis zur Übergabe wirksam");
      var hiddenRow=new TextReview(Prepare("D57"),report,Environment.TickCount64+120000);
      var rowState=new OfficeWriteState(slot,slot.Reset(),null);
      int finalRow=0;
      Check(hiddenRow.Claim() && Refused(()=>hiddenRow.Commit(()=>
      {
        if(++finalRow==6)sheet.Rows[57].Hidden=true;
        return true;
      },rowState)) && finalRow>=6 && sheet.Range["D57"].Value2==null && !hiddenRow.Claim(),
        "Ausgeblendete Zeile während der letzten Fensterprüfung bleibt leer");
      sheet.Rows[57].Hidden=false;
      var free=Prepare("C8");
      free.Insert(report,()=>true);
      Check((string)excel.Selection.Address=="$B$3" && (string)sheet.Range["C8"].Value2==report,
        "Freie Nachbarzelle bei unveränderter Arbeitsposition");
      var table=ExcelTable.Prepare(Selection.Read((object[,])sheet.Range["A1:B4"].Value2,"A1:B4")!);
      OfficeText Area(string address)
      {
        sheet.Range[address].Select();
        var target=OfficeText.Capture(xl,table);
        sheet.Range["B3"].Select();
        return target;
      }
      int steps=0;
      Area("F2:G5").Insert(table.Body,()=>{steps++;return true;});
      void LastCheck(string address,Action change,Func<bool> intact,string label)
      {
        int checks=0;
        var target=Area(address);
        bool refused=Refused(()=>target.Insert(table.Body,()=>
        {
          if(++checks==steps)change();
          return true;
        }));
        Check(steps>1 && checks==steps && refused && intact(),label);
      }
      LastCheck("I2:J5",()=>sheet.Range["J3"].Validation.Add(0),
        ()=>table.Empty((object)sheet.Range["I2:J5"].Value2),"Späte Datenregel sperrt die ganze Tabelle");
      LastCheck("L2:M5",()=>sheet.Range["L2"].AddComment("Eigene Überschrift folgt"),
        ()=>table.Empty((object)sheet.Range["L2:M5"].Value2),"Späte Kopfnotiz sperrt die ganze Tabelle");
      LastCheck("O2:P5",()=>sheet.Range["P4"].Value2="Redaktion",
        ()=>(string)sheet.Range["P4"].Value2=="Redaktion" && sheet.Range["O2"].Value2==null &&
          sheet.Range["P5"].Value2==null,"Späte Korrektur sperrt die ganze Tabelle");
      LastCheck("R2:S5",()=>sheet.Range["S4"].NumberFormat="@",
        ()=>table.Empty((object)sheet.Range["R2:S5"].Value2),"Später Formatwechsel sperrt die ganze Tabelle");
      // The note outside the target forces a second pass over every cell.
      // Cancel after the initial pass and before the single range assignment.
      var large=new object[41,6];
      for(int col=0;col<6;col++)large[0,col]=col==0?"Auftrag":"Tag "+col;
      for(int row=1;row<=40;row++)
      {
        large[row,0]="Lieferung "+row;
        for(int col=1;col<6;col++)large[row,col]=(double)(row+col);
      }
      var batch=ExcelTable.Prepare(Selection.Read(large,"A1:F41")!);
      sheet.Range["A14:F54"].Select();
      int rowsSeen=0;
      Check(Refused(()=>OfficeText.Capture(xl,batch,()=>++rowsSeen<3)) && rowsSeen==3,
        "Abbruch beim Prüfen des großen Zielbereichs");
      var bulk=OfficeText.Capture(xl,batch);
      sheet.Range["B3"].Select();
      int ticks=0;
      var pending=new TextReview(bulk,batch.Body,Environment.TickCount64+120000);
      Check(pending.Claim() && Refused(()=>pending.Commit(()=>++ticks<batch.Rows+5)) &&
        ticks==batch.Rows+5 && batch.Empty((object)sheet.Range["A14:F54"].Value2) && !pending.Claim(),
        "Stopp in der zweiten Prüfung lässt alle 246 Zellen leer");
      book.Save();
      book.Close(false);book=null;
      book=excel.Workbooks.Open(FileAt("Prüfliste.xlsx"));
      sheet=book.Worksheets[1];
      Check((string)sheet.Range["C8"].Value2==report && sheet.Range["C3"].Value2==null &&
        (string)sheet.Range["C4"].Value2=="Selbst eingetragen" && (bool)sheet.Range["C5"].HasFormula &&
        (int)sheet.Range["C2"].Validation.Type==1 && sheet.Range["C2"].Value2==null,
        "Excel nach erneutem Öffnen mit Eingabe, Regel und Formel");
      xl=OfficeWindow.Inspect((nint)(int)excel.Hwnd)!;
      var pinned=Area("U2:V5");
      var otherReview=new TextReview(pinned,table.Body,Environment.TickCount64+120000);
      dynamic other=book.Worksheets.Add();
      other.Name="Wochenplan";
      other.Range["U2"].Value2="Meine Überschrift";
      other.Range["V4"].Select();
      FieldEnergy.Front(xl);
      var front=ForegroundPartner.Capture(xl.Handle)!;
      Check(Refused(()=>pinned.Insert(table.Body,()=>true)),"Normaler Eintrag nach einem Blattwechsel gesperrt");
      Check(otherReview.Claim() && otherReview.CommitBeside(front,()=>true) &&
        table.Matches((object)sheet.Range["U2:V5"].Value2) && (string)other.Range["U2"].Value2=="Meine Überschrift" &&
        (string)excel.ActiveSheet.Name=="Wochenplan" && (string)excel.Selection.Address=="$V$4",
        "Nebenbei im anderen Blatt, trotz gleicher Zelladressen");
      Check(!otherReview.Claim() && Refused(()=>otherReview.CommitBeside(front,()=>true)),
        "Blattwechsel verbraucht die Freigabe genau einmal");
      sheet.Activate();
      var lateArea=new TextReview(Area("X2:Y5"),table.Body,Environment.TickCount64+120000);
      other.Activate();
      other.Range["Y4"].Select();
      int lastArea=0;
      var areaWrite=new OfficeWriteState(slot,slot.Reset(),null);
      // Include the two scans of all four rows. C6 contains a comment.
      int areaCheck=2*table.Rows+5;
      Check(lateArea.Claim() && Refused(()=>lateArea.CommitBeside(front,()=>
      {
        if(++lastArea==areaCheck)sheet.Range["Y4"].Value2="Eigene Zahl";
        return true;
      },areaWrite)) && lastArea>=areaCheck && (string)sheet.Range["Y4"].Value2=="Eigene Zahl" &&
        ((object[,])sheet.Range["X2:Y5"].Value2).Cast<object?>().Count(x=>x!=null)==1 &&
        (string)excel.ActiveSheet.Name=="Wochenplan" && (string)excel.Selection.Address=="$Y$4",
        "Späte Eingabe auf anderem Arbeitsblatt sperrt die ganze Tabelle");
      void GuardTable(string address,Action change,string label)
      {
        sheet.Activate();
        var review=new TextReview(Area(address),table.Body,Environment.TickCount64+120000);
        other.Activate();
        other.Range["Y4"].Select();
        int checks=0;
        Check(review.Claim() && Refused(()=>review.CommitBeside(front,()=>
        {
          if(++checks==areaCheck)change();
          return true;
        },areaWrite)) && checks>=areaCheck && table.Empty((object)sheet.Range[address].Value2) &&
          !review.Claim() && (string)excel.ActiveSheet.Name=="Wochenplan" && (string)excel.Selection.Address=="$Y$4",label);
      }
      GuardTable("AA2:AB5",()=>sheet.Range["AB4"].Validation.Add(0),
        "Neue Datenregel während der Fensterprüfung schützt alle acht Zellen");
      GuardTable("AD2:AE5",()=>sheet.Range["AE5"].AddComment("Zahl kontrollieren"),
        "Neue Notiz während der Fensterprüfung schützt alle acht Zellen");
      GuardTable("AG2:AH5",()=>sheet.Range["AH4"].NumberFormat="@",
        "Geändertes Zahlenformat während der Fensterprüfung schützt die Tabelle");
      sheet.Activate();
      var target=Prepare("W4");
      bool TrySheet(Func<bool>? current=null)
      {
        var review=new TextReview(target,report,Environment.TickCount64+120000);
        if(!review.Claim())throw new Exception("Test review expired");
        return review.CommitBeside(front,current??(()=>true));
      }
      Check(Refused(()=>TrySheet()),"Blattaktion im Zielblatt gesperrt");
      other.Activate();
      sheet.Visible=0;
      Check(Refused(()=>TrySheet()),"Verstecktes Zielblatt gesperrt");
      sheet.Visible=-1;
      sheet.Protect();
      Check(Refused(()=>TrySheet()),"Nachträglich geschütztes Zielblatt gesperrt");
      sheet.Unprotect();
      var original=(string)sheet.Name;
      sheet.Name="Ungeprüft";
      Check(Refused(()=>TrySheet()),"Umbenanntes Zielblatt gesperrt");
      sheet.Name=original;
      sheet.Select(false);
      Check((int)excel.ActiveWindow.SelectedSheets.Count==2 && Refused(()=>TrySheet()),
        "Gruppierte Blätter bleiben auch im Nebenbei-Modus gesperrt");
      other.Select(true);
      int calls=0;
      Check(Refused(()=>TrySheet(()=>
      {
        if(++calls==4)sheet.Activate();
        return true;
      })) && calls==4 && sheet.Range["W4"].Value2==null,"Rückkehr ins Zielblatt während der Freigabe stoppt das Schreiben");
      other.Select(true);
      other.Range["W4"].Value2="Meine Fassung";
      other.Range["W4"].Select();
      var sequence=OfficeWindow.GetForegroundWindow();
      using(var focus=new FieldSlides.Monitor(xl.Handle))
      {
        Check(TrySheet() && (string)sheet.Range["W4"].Value2==report &&
          (string)other.Range["W4"].Value2=="Meine Fassung" && (string)excel.Selection.Address=="$W$4" &&
          (string)excel.ActiveSheet.Name=="Wochenplan" && sequence==xl.Handle && focus.Switches==0,
          "Text in identischer Adresse auf zwei Blättern voneinander getrennt");
      }
      book.Save();
      book.Close(false);book=null;
      book=excel.Workbooks.Open(FileAt("Prüfliste.xlsx"),0,true);
      Check((string)book.Worksheets["Wochenplan"].Range["W4"].Value2=="Meine Fassung" &&
        (string)book.Worksheets[original].Range["W4"].Value2==report &&
        table.Matches((object)book.Worksheets[original].Range["U2:V5"].Value2),
        "Beide Arbeitsblätter nach erneutem Öffnen geprüft");
    }
    finally {if(book!=null)book.Close(false);}
    excel.Visible=false;

    dynamic word=owner.Open("Word");
    if((int)word.Documents.Count!=0)throw new InvalidOperationException();
    dynamic? doc=null;
    try
    {
      const string start="Prüfplan\r\rEigene Notizen";
      int pos=start.IndexOf('\r')+1;
      OfficeWindow Blank()
      {
        if(doc!=null){doc.Close(0);doc=null;}
        doc=word.Documents.Add();
        doc.Content.Text=start;
        word.Visible=true;
        doc.Range(pos,pos).Select();
        return OfficeWindow.Inspect((nint)(int)doc.ActiveWindow.Hwnd)!;
      }
      OfficeText Prepare()
      {
        var target=OfficeText.Capture(Blank());
        doc!.Range(0,0).Select();
        return target;
      }
      var marked=Prepare();
      doc!.Bookmarks.Add("Bearbeitung",doc.Range(pos,pos+1));
      doc.Range(pos,pos).Select();
      var win=OfficeWindow.Inspect((nint)(int)doc.ActiveWindow.Hwnd)!;
      Check(Refused(()=>OfficeText.Capture(win)),"Textmarke im leeren Absatz sperrt die Vorschau");
      doc.Range(0,0).Select();
      Check(Refused(()=>marked.Insert(report,()=>true)) && (string)doc.Content.Text==start+"\r",
        "Später hinzugefügte Word-Textmarke bleibt unangetastet");
      var spanning=Prepare();
      doc.Bookmarks.Add("Abschnitte",doc.Range(pos-2,pos+2));
      Check(Refused(()=>spanning.Insert(report,()=>true)) && (string)doc.Content.Text==start+"\r",
        "Absatz innerhalb einer längeren Textmarke bleibt unangetastet");
      var nearby=Prepare();
      doc.Comments.Add(doc.Range(0,pos-1),"Titel geprüft");
      doc.Range(0,0).Select();
      nearby.Insert(report,()=>true);
      Check((int)doc.Comments.Count==1 && (string)doc.Comments[1].Scope.Text=="Prüfplan" &&
        (string)doc.Content.Text==start.Insert(pos,report)+"\r","Anmerkung zum Titel bleibt vom Bericht getrennt");
      var annotated=Prepare();
      doc.Comments.Add(doc.Range(pos-3,pos+4),"Rückfrage offen");
      doc.Range(0,0).Select();
      string before=(string)doc.Content.Text;
      Check((int)doc.Comments[1].Scope.Start<=pos && (int)doc.Comments[1].Scope.End>pos,
        "Word ordnet den Kommentar tatsächlich dem Zielbereich zu");
      Check(Refused(()=>annotated.Insert(report,()=>true)) && (int)doc.Comments.Count==1 &&
        (string)doc.Content.Text==before,"Kommentierter leerer Absatz bleibt frei");
      Late(Prepare(),()=>doc.Range(pos,pos).Select(),
        ()=> (int)word.Selection.Start==pos && (string)doc.Content.Text==start+"\r",
        "Cursor kehrt vor dem Schreiben zum Zielabsatz zurück");
      Late(Prepare(),()=>doc.Range(pos,pos).InsertBefore("Eigene Eingabe"),
        ()=>(string)doc.Content.Text==start.Insert(pos,"Eigene Eingabe")+"\r",
        "Letzte Eingabe im Word-Absatz bleibt allein stehen");
      Late(Prepare(),()=>doc.TrackRevisions=true,
        ()=>(int)doc.Revisions.Count==0 && (string)doc.Content.Text==start+"\r",
        "Spät aktivierte Änderungsnachverfolgung sperrt Word");
      Late(Prepare(),()=>doc.TrackRevisions=true,
        ()=>(int)doc.Revisions.Count==0 && (string)doc.Content.Text==start+"\r",
        "Änderungsnachverfolgung direkt an der Schreibgrenze",4);
      Late(Prepare(),()=>doc.Range(pos,pos).InsertBefore("A"),
        ()=>(string)doc.Content.Text==start.Insert(pos,"A")+"\r","Word-Text direkt an der Schreibgrenze",4);
      var lateParagraph=new TextReview(Prepare(),report,Environment.TickCount64+120000);
      var wordSlot=new SlidePlacement();
      var wordWrite=new OfficeWriteState(wordSlot,wordSlot.Reset(),null);
      int finalWord=0;
      Check(lateParagraph.Claim() && Refused(()=>lateParagraph.Commit(()=>
      {
        if(++finalWord==6)doc.Range(pos,pos).InsertBefore("Mein Absatz");
        return true;
      },wordWrite)) && finalWord>=6 && (string)doc.Content.Text==start.Insert(pos,"Mein Absatz")+"\r",
        "Eingabe während der letzten Fensterprüfung bleibt allein im Absatz");
      var lateComment=new TextReview(Prepare(),report,Environment.TickCount64+120000);
      int commentChecks=0;
      Check(lateComment.Claim() && Refused(()=>lateComment.Commit(()=>
      {
        if(++commentChecks==6)doc.Comments.Add(doc.Range(pos-3,pos+4),"Text kommt später");
        return true;
      },wordWrite)) && commentChecks>=6 && (int)doc.Comments.Count==1 &&
        (string)doc.Content.Text==start+"\r" && !lateComment.Claim(),
        "Übergreifender Kommentar während der Fensterprüfung schützt den Absatz");
      var free=Prepare();
      doc.Range(0,0).InsertBefore("Woche 2 · ");
      doc.Paragraphs[3].Range.Select();
      word.Selection.Collapse(1);
      word.Selection.TypeText("Weiter · ");
      free.Insert(report,()=>true);
      string expected="Woche 2 · Prüfplan\r"+report+"\rWeiter · Eigene Notizen\r";
      Check((string)doc.Content.Text==expected && (int)word.Selection.Start==expected.IndexOf("Eigene",StringComparison.Ordinal),
        "Beweglicher Absatz folgt Korrekturen und bewahrt die Schreibposition");
      doc.SaveAs2(FileAt("Prüfplan.docx"),16);
      doc.Close(0);doc=null;
      doc=word.Documents.Open(FileAt("Prüfplan.docx"),false,true);
      Check((string)doc.Content.Text==expected,"Word nach erneutem Öffnen mit allen drei Beiträgen");
    }
    finally {if(doc!=null)doc.Close(0);}
    if(failures.Count>0)throw new Exception(string.Join(" / ",failures));
    return 0;
  });
}
