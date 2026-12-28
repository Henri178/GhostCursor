using GhostCursor;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

internal static class FieldChart
{
  [DllImport("user32.dll")] private static extern uint GetClipboardSequenceNumber();
  internal static int Run(string directory)=>OfficeFixture.Verify(suite=>Run(suite,directory));
  private static int Run(OfficeFixture suite,string directory)
  {
    string root=Path.GetFullPath(directory);
    if(Directory.Exists(root) || File.Exists(root) || root.StartsWith(@"\\") ||
      Process.GetProcessesByName("POWERPNT").Length>0 || Process.GetProcessesByName("EXCEL").Length>0)
      throw new InvalidOperationException("Neuer lokaler Ordner und freie Testinstanzen erforderlich");
    Directory.CreateDirectory(root);
    var data=Selection.Read(new object[,]{{"Quartal","Umsatz"},{"Q1",13d},{"Q2",27d},{"Q3",21d},{"Q4",33d}},"A1:B5")!;
    var style=new Design(Look.Editorial);
    int failed=0;
    void Check(bool ok,string title)
    {
      Console.WriteLine((ok?"OK ":"FAIL ")+title);
      if(!ok)failed++;
    }
    void Inspect(object slideObject,string result)
    {
      dynamic slide=slideObject;
      if((int)slide.Shapes.Count!=1 || (int)slide.Shapes[1].HasChart!=-1)
      {
        Check(false,result+" · bearbeitbares Diagramm fehlt");
        return;
      }
      dynamic chart=slide.Shapes[1].Chart;
      int count=chart.SeriesCollection().Count;
      Check(count==1 && (int)chart.ChartType==65 && (string)chart.ChartTitle.Text==data.Title,
        result+" · Typ, Titel und Reihenanzahl");
      if(count<1)return;
      dynamic series=chart.SeriesCollection(1);
      int points=series.Points().Count;
      var values=series.Values as Array;
      var labels=series.XValues as Array;
      Console.WriteLine($"{result} · Reihen {count}, Punkte {points}, Werte {values?.Length}, Kategorien {labels?.Length}");
      Check(points==4 && Writer.MatchesValues(values,data,0),result+" · vier Zahlenwerte");
      Check(labels!=null && labels.Cast<object>().Select(x=>x.ToString()).SequenceEqual(data.Labels) &&
        (string)series.Name==data.Keys[0],result+" · Kategorien und Reihenname");
      Check((int)series.Format.Line.ForeColor.RGB==style.Palette[0],result+" · gewählte Farbe");
      Check(!(bool)series.Smooth && (bool)series.HasDataLabels &&
        Enumerable.Range(1,data.Count).All(i=>(string)series.DataLabels(i).Text==data.Format(data.Values[i-1,0])),
        result+" · keine geglätteten Zwischenwerte, direkte Beschriftung der vier Quartale");
    }

    dynamic ppt=suite.Open("PowerPoint");
    if((int)ppt.Presentations.Count!=0)throw new Exception("PowerPoint belegt");
    dynamic? deck=null;
    try
    {
      string path=Path.Combine(root,"Quartale.pptx");
      deck=ppt.Presentations.Add(-1);
      deck.Slides.Add(1,12);
      deck.Windows[1].View.GotoSlide(1);
      var window=OfficeWindow.Inspect(Process.GetProcessesByName("POWERPNT").Single().MainWindowHandle)!;
      FieldEnergy.Front(window);
      var target=window.Target()??throw new InvalidOperationException("Kein Ziel");
      Check(!target.NewSlide && target.LabelFor(Idea.Line)=="Neue Folie nach Folie 1" &&
        target.LabelFor(Idea.Table)=="PowerPoint · Folie 1","Vorschau nennt das tatsächliche Ziel je Format");
      uint clipboard=GetClipboardSequenceNumber();
      using(var focus=new FieldSlides.Monitor(window.Handle))
      {
        try
        {
          Writer.ApplyData(target,data,Idea.Line,()=>OfficeWindow.GetForegroundWindow()==window.Handle,style);
          Check(true,"Einfügen bestätigt");
        }
        catch(Exception ex){Check(false,"Einfügen · "+ex.GetType().Name+" · "+ex.Message);}
        Check(focus.Switches==0 && OfficeWindow.GetForegroundWindow()==window.Handle,
          "Keine Unterbrechung in PowerPoint · Wechsel "+focus.Switches);
        Check(GetClipboardSequenceNumber()==clipboard,"Zwischenablage unverändert");
      }
      deck.SaveAs(path,24);
      Check((int)deck.Slides.Count==2 && (int)deck.Slides[1].SlideID==target.Id &&
        (int)deck.Slides[1].Shapes.Count==0 && (int)deck.Windows[1].View.Slide.SlideID==target.Id,
        "Aktive leere Folie bleibt unverändert");
      Inspect((object)deck.Slides[2],"Vor Schließen");
      deck.Close();deck=null;
      deck=ppt.Presentations.Open(path,-1,0,0);
      Check((int)deck.Slides.Count==2 && (int)deck.Slides[1].Shapes.Count==0,"Ursprüngliche Folie nach Öffnen");
      Inspect((object)deck.Slides[2],"Nach Öffnen");
      deck.Slides[2].Export(Path.Combine(root,"Quartale.png"),"PNG",1200,675);
      return failed==0?0:2;
    }
    finally
    {
      if(deck!=null){deck.Saved=-1;deck.Close();}
    }
  }
}
