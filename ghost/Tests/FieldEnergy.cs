using GhostCursor;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;

internal static class FieldEnergy
{
  // K52 is the third row, second column in the reviewed range J50:L56.
  internal static bool NoteOnly(object[,] cells)=>cells.GetLength(0)==7 && cells.GetLength(1)==3 &&
    Equals(cells[cells.GetLowerBound(0)+2,cells.GetLowerBound(1)+1],"Meine Notiz") &&
    cells.Cast<object?>().Count(x=>x!=null)==1;

  // Statistisches Bundesamt, news release 073, 6 March 2026.
  // Six selected sources, not a decomposition of all grid feed-in.
  // Percent changes are published values, not computed from rounded volumes.
  private const string Url="https://www.destatis.de/DE/Presse/Pressemitteilungen/2026/03/PD26_073_43312.html";
  private static readonly (string Name,double Previous,double Current,double Change)[] Rows=[
    ("Kohle",97.3,96.8,-0.5),("Erdgas",64.1,70.6,10.2),("Windkraft",136.3,131.3,-3.6),
    ("Biogas",28.2,27.4,-3.0),("Photovoltaik",59.7,70.1,17.4),("Wasserkraft",20.4,15.8,-22.5)];
  [DllImport("user32.dll")] private static extern bool SetForegroundWindow(nint hwnd);
  [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint hwnd,out int pid);
  internal static void Front(OfficeWindow window)
  {
    if(OfficeWindow.Inspect(window.Handle)!=window) throw new Exception("Window owner changed");
    if(OfficeWindow.GetForegroundWindow()==window.Handle)return;
    SetForegroundWindow(window.Handle);
    if(!SpinWait.SpinUntil(()=>OfficeWindow.GetForegroundWindow()==window.Handle,500))
    {
      var testWindow=System.Windows.Automation.AutomationElement.FromHandle(window.Handle);
      string expected=window.App switch { "POWERPNT"=>"PPTFrameClass","WINWORD"=>"OpusApp","EXCEL"=>"XLMAIN",_=>throw new Exception() };
      if(testWindow.Current.ProcessId!=window.Pid || testWindow.Current.ClassName!=expected ||
        OfficeWindow.Inspect(window.Handle)!=window)
        throw new Exception("Test window owner changed");
      testWindow.SetFocus();
    }
    if(!SpinWait.SpinUntil(()=>OfficeWindow.GetForegroundWindow()==window.Handle,4000))
      throw new Exception("Test window not active: "+window.App);
  }
  internal static int Run(string directory,int testPid=0)=>OfficeFixture.Verify(suite=>Run(suite,directory,testPid));
  private static int Run(OfficeFixture suite,string directory,int testPid)
  {
    if(Directory.Exists(directory)) throw new IOException("Use a new output directory");
    Directory.CreateDirectory(directory);
    string FileAt(string name)=>Path.GetFullPath(Path.Combine(directory,name));
    var verdict=new Dictionary<string,bool>();
    void Test(string title,bool pass)
    {
      Console.WriteLine((pass?"OK ":"FAIL ")+title);
      verdict.Add(title,pass);
    }
    if(Process.GetProcessesByName("POWERPNT").Any(p=>p.MainWindowHandle!=0))throw new Exception("PowerPoint already open");
    var previous=Process.GetProcessesByName("EXCEL").Select(p=>p.Id).ToHashSet();
    dynamic excel=suite.Open("Excel");
    GetWindowThreadProcessId((nint)(int)excel.Hwnd,out int pid);
    if(pid==0 || previous.Contains(pid) || (int)excel.Workbooks.Count!=0) throw new Exception("Excel is not isolated");
    dynamic? book=null,ppt=null,deck=null;
    try
    {
      book=excel.Workbooks.Add();
      dynamic sheet=book.Worksheets[1];
      sheet.Name="Netzeinspeisung";
      sheet.Range["A1:E1"].Merge();
      sheet.Range["A1"].Value2="Strom in Deutschland   /   Netzeinspeisung 2024 und 2025";
      sheet.Range["A1"].Font.Size=18;
      sheet.Range["A1"].Font.Bold=true;
      sheet.Range["A1"].Font.Color=0x584C12;
      sheet.Range["A1"].RowHeight=36;
      sheet.Range["A2"].Value2="Auswahl von sechs Energieträgern. Angaben für 2024 endgültig, 2025 vorläufig.";
      sheet.Range["A5:E5"].Value2=new object[,]{{"Energieträger","2024 · Mrd. kWh","2025 · Mrd. kWh (vorläufig)","Differenz · Mrd. kWh","Änderung laut Destatis"}};
      sheet.Range["A5:E5"].Interior.Color=0x584C12;
      sheet.Range["A5:E5"].Font.Color=0xFFFFFF;
      sheet.Range["A5:E5"].Font.Bold=true;
      sheet.Range["A5:E11"].RowHeight=24;
      sheet.Range["A5:E11"].VerticalAlignment=-4108;
      sheet.Range["A:E"].ColumnWidth=26;
      sheet.Range["C:C"].ColumnWidth=33;
      for(int i=0;i<Rows.Length;i++)
      {
        var row=Rows[i];int r=i+6;
        sheet.Cells[r,1].Value2=row.Name;
        sheet.Cells[r,2].Value2=row.Previous;
        sheet.Cells[r,3].Value2=row.Current;
        sheet.Cells[r,4].Formula=$"=ROUND(C{r}-B{r},1)";
        sheet.Cells[r,5].Value2=row.Change/100;
        if(i%2==0)sheet.Range[$"A{r}:E{r}"].Interior.Color=0xF5F4EB;
      }
      string amountFormat="0"+(string)excel.DecimalSeparator+"0";
      sheet.Range["B6:D11"].NumberFormatLocal=amountFormat;
      sheet.Range["E6:E11"].NumberFormatLocal=amountFormat+"%";
      sheet.Range["A13"].Value2="Differenzen aus gerundeten Mengen. Die prozentuale Veränderung stammt aus der amtlichen Tabelle.";
      sheet.Range["A14"].Value2="Quelle: Statistisches Bundesamt, Pressemitteilung 073 vom 06.03.2026";
      sheet.Range["A15"].Value2=Url;
      sheet.Range["A18:B18"].Value2=new object[,]{{"Energieträger","Änderung 2025 zum Vorjahr (vorläufig)"}};
      sheet.Range["A18:B18"].Font.Bold=true;
      sheet.Range["B18"].WrapText=true;
      sheet.Range["A18"].RowHeight=32;
      for(int i=0;i<Rows.Length;i++)
      {
        sheet.Cells[i+19,1].Formula=$"=A{i+6}";
        sheet.Cells[i+19,2].Formula=$"=E{i+6}";
      }
      sheet.Range["B19:B24"].NumberFormatLocal=amountFormat+"%";
      Test("Prozentzahl wird mit der lokalen Dezimalstelle angezeigt",
        ((string)sheet.Range["E10"].Text).Contains("17"+(string)excel.DecimalSeparator+"4"));
      sheet.Calculate();
      book.SaveAs(FileAt("Netzeinspeisung.xlsx"),51);
      excel.Visible=true;
      book.Activate();
      var source=OfficeWindow.Inspect((nint)(int)excel.Hwnd)??throw new Exception("Excel window missing");
      if(source.Pid!=pid)throw new Exception("Excel process changed");
      Front(source);
      var live=new Session{Style=new(Look.Editorial,3,true)};
      void Hold(string area)
      {
        sheet.Range[area].Select();live.Observe(source);Thread.Sleep(310);live.Observe(source);
      }
      Hold("A5:E11");
      Test("Mengen und Prozent gemeinsam werden nicht als einheitliche Reihe verarbeitet",!live.Prepared);
      Hold("A18:B24");
      var rate=live.PinSheet(live.PendingSheet!)??throw new Exception("No rates");
      var change=ParallelPlan.Prepare(rate,default).Items.Single(i=>i.Kind==TaskKind.Deck);
      Test("Formeln und Prozentwerte bleiben als solche erkennbar",rate.Data!.Percent &&
        change.Body.Contains("Wasserkraft   -22,5 %") && change.Body.Contains("Photovoltaik   17,4 %"));
      sheet.Range["B22"].NumberFormatLocal=amountFormat;
      Hold("A18:B24");
      Test("Abweichende Formatierung innerhalb einer Spalte blockiert die Übernahme",!live.Prepared);
      sheet.Range["B22"].NumberFormatLocal=amountFormat+"%";
      sheet.Range["A8"].EntireRow.Hidden=true;
      Hold("A5:C11");
      Test("Ausgeblendete Zeilen werden nicht unbemerkt mitgenommen",(bool)sheet.Range["A8"].EntireRow.Hidden && !live.Prepared);
      sheet.Range["A8"].EntireRow.Hidden=false;
      sheet.Range["B5"].EntireColumn.Hidden=true;
      Hold("A5:C11");
      Test("Ausgeblendete Spalten bleiben außen vor",(bool)sheet.Range["B5"].EntireColumn.Hidden && !live.Prepared);
      sheet.Range["B5"].EntireColumn.Hidden=false;
      sheet.Range["A5:E11"].AutoFilter(1,"<>Kohle");
      Hold("A5:C11");
      Test("Gefilterte Tabellen schließen ausgeschlossene Daten aus",(bool)sheet.Range["A6"].EntireRow.Hidden && !live.Prepared);
      sheet.AutoFilterMode=false;
      Hold("A5:C11");
      var before=live.PendingSheet??throw new Exception("No data selected");
      Test("Beide Mengenreihen samt vorläufiger Kennzeichnung erfasst",before.Data.Keys[1].Contains("vorläufig") &&
        before.Data.Count==6 && before.Data.Series==2 && !before.Data.Percent);
      Test("Beschriftung der ersten Spalte erhalten",before.Data.Category=="Energieträger");
      sheet.Range["C10"].Value2=70.2;
      Test("Korrektur nach Auswahl stoppt veralteten Auftrag",live.PinSheet(before)==null);
      sheet.Range["C10"].Value2=70.1;
      Hold("A5:C11");
      var plan=ParallelPlan.Prepare(live.PinSheet(live.PendingSheet!)!,default);
      var insights=plan.Items.Single(i=>i.Kind==TaskKind.Deck);
      Console.WriteLine(insights.Body);
      Test("Größte absolute Zunahme und Abnahme samt richtigen Einheiten",insights.Body.Contains("Photovoltaik") &&
        insights.Body.Contains("+10,4") && insights.Body.Contains("Windkraft") &&
        insights.Body.Contains("-5,0") && insights.Body.Contains("Mrd. kWh") && insights.Body.Contains("vorläufig"));
      foreach(var item in plan.Items)
        ParallelDocuments.SaveNew(FileAt(item.Name+item.Extension),item,
          ParallelDocuments.Build(item,plan.Input.Style,"Quelle: Destatis, Mitteilung 073 vom 6. März 2026. Sechs ausgewählte Energieträger."));
      ppt=suite.Open("PowerPoint");
      if((int)ppt.Presentations.Count!=0)throw new Exception("PowerPoint in use");
      deck=ppt.Presentations.Add(-1);
      deck.PageSetup.SlideWidth=960;
      deck.PageSetup.SlideHeight=540;
      dynamic intro=deck.Slides.Add(1,12);
      // Prepare a non-empty existing client slide. GhostCursor must leave it
      // intact and put its editable chart on the next slide.
      void Block(string text,int x,int y,int width,int size,int color,bool serif=false)
      {
        dynamic shape=intro.Shapes.AddTextbox(1,x,y,width,46);
        dynamic content=shape.TextFrame.TextRange;
        content.Text=text;
        content.Font.Name=serif?"Georgia":"Aptos";
        content.Font.Size=size;
        content.Font.Bold=serif?-1:0;
        content.Font.Color.RGB=color;
      }
      const string title="Netzeinspeisung in Deutschland";
      Block(title,46,74,870,38,0x331C13,true);
      Block("ENERGIE     /     2024 UND 2025                                     AUSWAHL VON SECHS ENERGIETRÄGERN",48,36,860,13,0x584C12);
      Block("Mengenänderung gegenüber 2024",48,178,870,19,0x584C12,true);
      Block(insights.Pages![0].Points[0],48,221,850,20,0x331C13);
      Block(insights.Pages[0].Points[1],48,260,850,20,0x331C13);
      Block("Prozentuale Veränderung laut Destatis",48,336,860,19,0x584C12,true);
      Block(change.Pages![0].Points[0]+"      /      "+change.Pages[0].Points[1],48,382,870,18,0x331C13);
      Block("Quelle: Destatis, Mitteilung 073 vom 6. März 2026. Werte für 2025 vorläufig. Differenzen aus gerundeten Mengen.",48,477,860,13,0x584C12);
      int initial=(int)intro.SlideID;
      Thread.Sleep(650);
      deck.Windows[1].Activate();
      nint h=Process.GetProcessesByName("POWERPNT").Select(p=>p.MainWindowHandle).Single(h=>h!=0);
      var target=OfficeWindow.Inspect(h)??throw new Exception("PowerPoint window missing");
      if(OfficeWindow.GetForegroundWindow()!=h) ppt.ActiveWindow.Activate();
      Front(target);
      live.Observe(target);
      var suggestion=live.Current??throw new Exception("No chart prepared");
      Test("Vor Bestätigung bleibt die Titelfolie allein",(int)deck.Slides.Count==1);
      Console.WriteLine("Vorschlag "+suggestion.Options.First());
      live.Commit(suggestion,suggestion.Options.First(),()=>OfficeWindow.GetForegroundWindow()==h);
      Test("Titelfolie steht unverändert vor dem Ergebnis",(int)deck.Slides.Count==2 && (int)deck.Slides[1].SlideID==initial &&
        (string)deck.Slides[1].Shapes[1].TextFrame.TextRange.Text==title && (int)deck.Slides[1].Shapes.Count==8);
      if(testPid>0)
        FieldReview.Run(testPid,source,target,(object)deck,Test,suite,FileAt("Besprechung.docx"));
      var file=FileAt("Jahresvergleich.pptx");
      deck.SaveAs(file,24);
      deck.Close();deck=null;
      deck=ppt.Presentations.Open(file,-1,0,0);
      dynamic chart=deck.Slides[2].Shapes[1].Chart;
      bool accurate=(int)chart.SeriesCollection().Count==2;
      for(int j=0;j<2;j++)
      {
        dynamic series=chart.SeriesCollection(j+1);
        var labels=((Array)series.XValues).Cast<object>().Select(x=>x.ToString()).ToArray();
        var values=((Array)series.Values).Cast<object>().Select(x=>Convert.ToDouble(x)).ToArray();
        accurate&=labels.SequenceEqual(Rows.Select(x=>x.Name)) && values.SequenceEqual(Rows.Select(x=>j==0?x.Previous:x.Current)) &&
          (string)series.Name==before.Data.Keys[j];
      }
      Test("Nach erneutem Öffnen stimmen 12 Werte, 6 Kategorien und beide Serien",accurate);
      Test("Diagramm nennt den Inhalt statt nur Vergleich",((string)chart.ChartTitle.Text).Contains("Energieträger"));
      deck.Slides[2].Export(FileAt("Diagramm.png"),"PNG",1200,675);
      deck.Slides[1].Export(FileAt("Bericht.png"),"PNG",1200,675);
      if(testPid>0)
      {
        Test("Freigegebene Inhalte und redaktionelle Folie nach Neustart",
          (int)deck.Slides.Count==9 && (string)deck.Slides[9].Shapes[1].TextFrame.TextRange.Text=="Was die Zahlen aussagen" &&
          Enumerable.Range(0,6).All(i=>(string)deck.Slides[i+3].Shapes[3].TextFrame.TextRange.Text==insights.Pages![i%3].Heading));
        for(int i=3;i<=9;i++)deck.Slides[i].Export(FileAt($"Folie-{i}.png"),"PNG",1200,675);
      }
      Test("Excel-Formeln und veröffentlichte Rate unverändert", Math.Abs((double)sheet.Range["D10"].Value2-10.4)<1e-8 &&
        Math.Abs((double)sheet.Range["E10"].Value2-0.174)<1e-8 && (bool)sheet.Range["D10"].HasFormula);
      if(testPid>0)
      {
        book.Save();
        book.Close(false);
        book=null;
        book=excel.Workbooks.Open(FileAt("Netzeinspeisung.xlsx"),0,true);
        dynamic reopened=book.Worksheets["Netzeinspeisung"];
        Test("Drei Ziele · Excel nach erneutem Öffnen mit allen Werten und eigener Eingabe",
          ((object[,])reopened.Range["A5:C11"].Value2).Cast<object>().SequenceEqual(
            ((object[,])reopened.Range["J41:L47"].Value2).Cast<object>()) &&
          (string)reopened.Range["G5"].Value2=="Redaktion" && reopened.Range["J14"].Value2==null);
        dynamic agenda=book.Worksheets["Besprechung"];
        Test("Besprechungsblatt nach erneutem Öffnen mit eigener Notiz und ohne Übertrag",
          (string)agenda.Range["K43"].Value2=="Budget noch offen" &&
          ((object[,])agenda.Range["J41:L47"].Value2).Cast<object?>().Count(x=>x!=null)==1);
        Test("Kollision nach erneutem Öffnen · K52 enthält die einzige Eingabe",
          NoteOnly((object[,])reopened.Range["J50:L56"].Value2) && reopened.Range["J50:L56"].HasFormula is false);
      }
      return verdict.Values.All(x=>x)?0:2;
    }
    finally
    {
      File.WriteAllText(FileAt("Pruefung.json"),JsonSerializer.Serialize(verdict));
      try
      {
        if(deck!=null){deck.Saved=-1;deck.Close();}
      }
      finally
      {
        if(book!=null)book.Close(false);
      }
    }
  }
}
