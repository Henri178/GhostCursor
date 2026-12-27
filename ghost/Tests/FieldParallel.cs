using GhostCursor;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

internal static class FieldParallel
{
  [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint hwnd,out int pid);
  internal static int Run(string directory)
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
    dynamic excel=Activator.CreateInstance(Type.GetTypeFromProgID("Excel.Application",true)!)!;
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
      var research=Literature.Search("wind power Germany",default);
      var plan=ParallelPlan.Prepare(input,default);
      Check(plan.Items.Any(x=>x.Kind==TaskKind.Brief),"Word-Bericht zur Excel-Auswahl");
      var report=plan.Items.Single(x=>x.Kind==TaskKind.Brief).Body;
      Check(report.Contains("Nord") && report.Contains("+14,0"),"Jahresvergleich im Bericht");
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
      Check((string)sheet.Range["E2"].Value2=="Meine Eingabe" && (bool)sheet.Range["E3"].HasFormula &&
        (string)sheet.Range["E4"].Value2==report,"Excel nach erneutem Öffnen");
      word=Activator.CreateInstance(Type.GetTypeFromProgID("Word.Application",true)!)!;
      if((int)word.Documents.Count!=0)throw new Exception("Word busy");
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
      review.Commit(()=>true);
      word.Selection.TypeText("Fortsetzung ");
      Check(((string)doc.Content.Text).Contains("Weiterarbeiten · Fortsetzung Meine Notizen"),"Word-Cursor erhalten");
      Reject(()=>paragraph.Insert(report,()=>true),"Ausgefüllter Absatz gesperrt");
      doc.Save();
      doc.Close(0);doc=null;
      doc=word.Documents.Open(FileAt("Bericht.docx"));
      Check(((string)doc.Content.Text).ReplaceLineEndings("\n").Contains("Projekt Testpark\n"+report+"\nWeiterarbeiten"),
        "Mitgewanderter Absatz nach erneutem Öffnen");
      var result=research.GetAwaiter().GetResult();
      Check(result.Body.Contains("https://europepmc.org/article/MED/"),"Öffentliche Recherche mit Fundstellen");
      File.WriteAllText(FileAt("Recherche.txt"),result.Body);
      ppt=Activator.CreateInstance(Type.GetTypeFromProgID("PowerPoint.Application",true)!)!;
      if((int)ppt.Presentations.Count!=0)throw new Exception("PowerPoint busy");
      deck=ppt.Presentations.Add(-1);
      for(int i=1;i<=3;i++)deck.Slides.Add(i,12);
      deck.Windows[1].View.GotoSlide(3);
      var power=OfficeWindow.Inspect(Process.GetProcessesByName("POWERPNT").Single().MainWindowHandle)!;
      var placement=new SlidePlacement();
      var draft=SlideReview.Prepare(plan);
      var first=placement.Reset();
      var before=placement.Show(first,SlideAnchor.Capture(power,1),draft,Design.Default)!;
      var id=placement.Reset();
      var after=placement.Show(id,SlideAnchor.Capture(power,2),draft,Design.Default)!;
      Check(!placement.Claim(first,before) && placement.Claim(id,after),"Neues Folienziel verdrängt altes");
      placement.Insert(id,after,()=>OfficeWindow.Inspect(power.Handle)==power);
      deck.SaveAs(FileAt("Testpark.pptx"));
      deck.Close();deck=null;
      deck=ppt.Presentations.Open(FileAt("Testpark.pptx"),-1,0,0);
      Check((int)deck.Slides.Count==6,"Folienzahl nach erneutem Öffnen");
      for(int i=0;i<draft.Pages!.Length;i++)
      {
        dynamic slide=deck.Slides[i+3];
        slide.Export(FileAt($"Seite-{i}.png"),"PNG",1200,675);
        var page=draft.Pages[i];
        Check((string)slide.Shapes[3].TextFrame.TextRange.Text==page.Heading &&
          (string)slide.Shapes[3].TextFrame.TextRange.Font.Name==(string)slide.Design.SlideMaster.Theme.ThemeFontScheme.MajorFont(1).Name,
          "Titel und Masterschrift "+i);
        for(int p=0;p<page.Points.Length;p++)
        {
          dynamic shape=slide.Shapes[5+p*2];
          Check((string)shape.TextFrame.TextRange.Text==page.Points[p] &&
            (float)shape.TextFrame.TextRange.BoundHeight<=(float)shape.Height+1,"Text und Platz "+i+"."+p);
        }
      }
    }
    finally
    {
      if(deck!=null){deck.Saved=-1;deck.Close();}
      if(ppt is {} slidesApp && (int)slidesApp.Presentations.Count==0)slidesApp.Quit();
      if(doc!=null)doc.Close(0);
      if(word is {} wordApp && (int)wordApp.Documents.Count==0)wordApp.Quit(0);
      if(book!=null)book.Close(false);
      if((int)excel.Workbooks.Count==0)excel.Quit();
    }
    return 0;
  }
}
