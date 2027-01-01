using GhostCursor;
using System.IO;

// A ticket report next to a real Excel ListObject. Every edit goes through
// an Office object belonging to this fixture, including the foreground note.
internal static class FieldTour
{
  internal static int Run(string directory)=>OfficeFixture.Verify(owner=>
  {
    if(Directory.Exists(directory))throw new IOException("New directory required");
    string root=Directory.CreateDirectory(directory).FullName;
    string tickets=Path.Combine(root,"Vorverkauf.xlsx");
    string plan=Path.Combine(root,"Zugabe.docx");
    int failures=0;
    void Check(bool ok,string label)
    {
      Console.WriteLine((ok?"OK ":"FAIL ")+label);
      if(!ok)failures++;
    }
    bool Refused(Action work)
    {
      try {work();return false;}
      catch(InvalidOperationException){return true;}
    }
    const string note="Zusatzshow in Berlin prüfen";
    const string own="Wer klärt die Hallenbelegung?";
    var table=ExcelTable.Prepare(Selection.Read(new object[,]{
      {"Stadt","Vorjahr","Tickets"},{"Köln",560d,665d},{"Berlin",760d,1180d},{"Leipzig",420d,630d}},"A1:C4")!);
    dynamic excel=owner.Open("Excel"),word=owner.Open("Word");
    if((int)excel.Workbooks.Count!=0 || (int)word.Documents.Count!=0)throw new InvalidOperationException();
    dynamic? book=null,doc=null;
    try
    {
      book=excel.Workbooks.Add();
      dynamic sheet=book.Worksheets[1];
      sheet.Name="Tour";
      sheet.Range["B3:D6"].Value2=new object[,]{
        {"Ort","Kapazität","Reserviert"},{"Köln",900,40},{"Berlin",1300,85},{"Leipzig",780,90}};
      dynamic stock=sheet.ListObjects.Add(1,sheet.Range["B3:D6"],Type.Missing,1);
      stock.Name="Hallen";
      sheet.Range["K3:L5"].Value2=new object[,]{{"Ort","Crew"},{"Köln",12},{"Berlin",18}};
      sheet.ListObjects.Add(1,sheet.Range["K3:L5"],Type.Missing,1).Name="Helfer";
      sheet.Range["A:O"].ColumnWidth=18;
      book.SaveAs(tickets,51);
      excel.Visible=true;
      var xl=OfficeWindow.Inspect((nint)(int)excel.Hwnd)!;
      FieldEnergy.Front(xl);
      OfficeText At(string address,ExcelTable? data=null)
      {
        sheet.Range[address].Select();
        return OfficeText.Capture(xl,data);
      }
      Check(Refused(()=>At("E4")),"Freitext direkt rechts der Hallenliste gesperrt");
      Check(Refused(()=>At("C7")),"Freitext direkt unter der Hallenliste gesperrt");
      Check(Refused(()=>At("E7")),"Auch die gemeinsame Ecke bleibt frei");
      Check(Refused(()=>At("E3:G6",table)),"Zahlenblock direkt neben Hallenliste gesperrt");
      Check(Refused(()=>At("A6:C9",table)),"Überschneidung am unteren Rand gesperrt");
      Check(Refused(()=>At("H3:J6",table)),"Auch der linke Rand der zweiten Liste ist geschützt");
      Check(!Refused(()=>At("F3:H6",table)),"Eine Spalte Abstand genügt für den Ticketbericht");
      Check(!Refused(()=>At("B8:D11",table)),"Eine Zeile Abstand genügt für den Ticketbericht");
      if(failures!=0)return failures;

      TextReview Review(string address,ExcelTable? data=null)=>
        new(At(address,data),data?.Body??note,Environment.TickCount64+120000);
      var report=Review("F3:H6",table);
      var text=Review("F8");
      var late=Review("B8:D11",table);
      var lateText=Review("B9");
      var remote=Review("F11:H14",table);
      sheet.Range["A1"].Select();
      doc=word.Documents.Add();
      doc.Content.Text="HALO";
      doc.SaveAs2(plan,16);
      word.Visible=true;
      var win=OfficeWindow.Inspect((nint)(int)doc.ActiveWindow.Hwnd)!;
      FieldEnergy.Front(win);
      var front=ForegroundPartner.Capture(win.Handle)!;
      var slot=new SlidePlacement();
      bool Apply(TextReview review,int boundary,Action change)
      {
        if(!review.Claim())throw new Exception("Test review expired");
        var state=new OfficeWriteState(slot,slot.Reset(),null);
        int checks=0;
        return review.CommitBeside(front,()=>
        {
          if(++checks==boundary)change();
          return true;
        },state) && checks>=boundary;
      }
      using(var focus=new FieldSlides.Monitor(win.Handle))
      {
        Check(Apply(report,3,()=>doc.Range(4,4).InsertBefore("\r"+own)) &&
          table.Matches((object)sheet.Range["F3:H6"].Value2) && (string)doc.Content.Text=="HALO\r"+own+"\r",
          "Word-Eingabe und zwölf Excel-Zellen bei laufender Übergabe");
        Check(Apply(text,3,()=>sheet.Range["C4"].Value2=950) && (string)sheet.Range["F8"].Value2==note,
          "Notiz neben einer zeitgleich bearbeiteten Hallenliste");
        // Grow the existing list on the final foreground validation. Its
        // count does not change and both destinations are still empty.
        Check(Refused(()=>Apply(late,table.Rows+5,()=>stock.Resize(sheet.Range["B3:D7"]))) &&
          (string)stock.Range.Address=="$B$3:$D$7" && table.Empty((object)sheet.Range["B8:D11"].Value2) &&
          !late.Claim(),"Spätes Wachstum sperrt alle zwölf Zellen und verbraucht die Freigabe");
        Check(Refused(()=>Apply(lateText,6,()=>stock.Resize(sheet.Range["B3:D8"]))) &&
          (string)stock.Range.Address=="$B$3:$D$8" && sheet.Range["B9"].Value2==null && !lateText.Claim(),
          "Spätes Wachstum sperrt auch eine einzelne Notiz");
        Check(OfficeWindow.GetForegroundWindow()==win.Handle && focus.Switches==0 &&
          (string)excel.Selection.Address=="$A$1","Word bleibt vorne und Excel auf A1");
      }
      FieldEnergy.Front(xl);
      dynamic other=book.Worksheets.Add();
      other.Name="Plan";
      other.Range["F11"].Value2="Eigenes Budget";
      other.Range["F11"].Select();
      var partner=ForegroundPartner.Capture(xl.Handle)!;
      Check(remote.Claim() && remote.CommitBeside(partner,()=>true) &&
        (string)excel.ActiveSheet.Name=="Plan" && (string)excel.Selection.Address=="$F$11" &&
        (string)other.Range["F11"].Value2=="Eigenes Budget" && table.Matches((object)sheet.Range["F11:H14"].Value2),
        "Vom anderen Blatt aus neben zwei lokalen Excel-Listen");
      doc.Save();
      doc.Close(0);doc=null;
      book.Save();
      book.Close(false);book=null;
      book=excel.Workbooks.Open(tickets,0,true);
      sheet=book.Worksheets["Tour"];
      Check((string)sheet.ListObjects["Hallen"].Range.Address=="$B$3:$D$8" &&
        (double)sheet.Range["C4"].Value2==950 && (double)sheet.Range["D5"].Value2==85 &&
        table.Matches((object)sheet.Range["F3:H6"].Value2) && (string)sheet.Range["F8"].Value2==note &&
        (string)sheet.ListObjects["Helfer"].Range.Address=="$K$3:$L$5" && (double)sheet.Range["L5"].Value2==18 &&
        table.Matches((object)sheet.Range["F11:H14"].Value2) && (string)book.Worksheets["Plan"].Range["F11"].Value2=="Eigenes Budget" &&
        sheet.Range["B9"].Value2==null && sheet.Range["E4"].Value2==null,
        "Gespeicherte Liste, Bericht und Freiraum nach erneutem Öffnen");
      doc=word.Documents.Open(plan,false,true);
      Check((string)doc.Content.Text=="HALO\r"+own+"\r","Eigene Frage nach erneutem Öffnen von Word");
    }
    finally
    {
      try {if(doc!=null)doc.Close(0);}
      finally {if(book!=null)book.Close(false);}
    }
    return failures;
  });
}
