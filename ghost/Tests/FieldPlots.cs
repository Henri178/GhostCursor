using GhostCursor;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

// Compare the passive PPTX and the live, narrower target after a round trip
// through the local PowerPoint renderer. No active workbook or network.
internal static class FieldPlots
{
  [DllImport("user32.dll")] private static extern uint GetClipboardSequenceNumber();
  private static int failed;
  private static void Check(bool ok,string title)
  {
    Console.WriteLine((ok?"OK ":"FAIL ")+title);
    if(!ok)failed++;
  }

  private static void Inspect(object presentation,int first,WorkItem work,string prefix)
  {
    dynamic deck=presentation;
    float w=deck.PageSetup.SlideWidth,h=deck.PageSetup.SlideHeight;
    string name=Path.GetFileName(prefix);
    Check((int)deck.Slides.Count==first-1+work.Pages!.Length,name+" · Folienzahl");
    for(int i=0;i<work.Pages.Length;i++)
    {
      dynamic slide=deck.Slides[first+i];
      var expected=work.Pages[i];
      var plot=expected.Plot??throw new InvalidOperationException("Grafik fehlt");
      slide.Export($"{prefix}-{i+1}.png","PNG",1200,(int)Math.Round(1200*h/w));
      int paper=slide.Background.Fill.ForeColor.RGB;
      var texts=new List<string>();
      bool inside=true,contrast=true;
      for(int j=1;j<=(int)slide.Shapes.Count;j++)
      {
        dynamic shape=slide.Shapes[j];
        float x=shape.Left,y=shape.Top,width=shape.Width,height=shape.Height;
        inside&=x>=0 && y>=0 && x+width<=w+1 && y+height<=h+1;
        if((int)shape.HasTextFrame!=0 && (int)shape.TextFrame.HasText!=0)
        {
          dynamic range=shape.TextFrame.TextRange;
          texts.Add((string)range.Text);
          int ink=range.Font.Color.RGB;
          contrast&=Storyboard.Ink(paper,ink)==ink;
          // A complete TextRange includes the advance width of the final
          // paragraph mark. Measure only characters persisted in the box.
          dynamic glyphs=range.Characters(1,(int)range.Length);
          bool fit=(float)range.Font.Size>=14 && (float)glyphs.BoundHeight<=height+1 &&
            (float)glyphs.BoundWidth<=width+1 && (float)glyphs.BoundLeft>=x-1 &&
            (float)glyphs.BoundLeft+(float)glyphs.BoundWidth<=x+width+1 &&
            (float)glyphs.BoundTop>=y-1 && (float)glyphs.BoundTop+(float)glyphs.BoundHeight<=y+height+1;
          if(!fit)Console.WriteLine($"Maß {shape.Name} · {range.BoundWidth:0.0} × {range.BoundHeight:0.0} in {width:0.0} × {height:0.0}");
          inside&=fit;
        }
        else
        {
          int color=shape.Fill.ForeColor.RGB;
          contrast&=Storyboard.Ink(paper,color)==color;
        }
      }
      string label=name+" · "+(i+1);
      Check(inside,label+" · Schrift und Ränder");
      Check(contrast,label+" · Kontrast");
      Check(texts.Contains(expected.Heading) && texts.Contains(plot.Category) && texts.Contains(expected.Points[^1]) &&
        plot.Findings.All(f=>texts.Contains(f.Caption) && texts.Contains(f.Detail)) &&
        plot.Findings.Select(f=>f.Line).SequenceEqual(expected.Points[..^1]) &&
        plot.Rows.All(r=>texts.Contains(r.Label) && texts.Contains(r.Value)),label+" · alle Messwerte und Befunde");
      dynamic axis=slide.Shapes["GC Nulllinie"];
      float origin=(float)axis.Left+(float)axis.Width/2;
      bool scale=true;
      double unit=0;
      for(int r=0;r<plot.Rows.Length;r++)
      {
        var row=plot.Rows[r];
        if(row.Distance==0)continue;
        dynamic bar=slide.Shapes["GC Balken "+(r+1)];
        float edge=(float)bar.Left+(row.Distance<0?(float)bar.Width:0);
        if(unit==0)unit=(float)bar.Width/Math.Abs(row.Distance);
        scale&=Math.Abs(edge-origin)<.15f && Math.Abs((float)bar.Width-Math.Abs(row.Distance)*unit)<.15f &&
          (float)slide.Shapes["GC Zeile "+(r+1)].Left+(float)slide.Shapes["GC Zeile "+(r+1)].Width<(float)bar.Left &&
          (float)bar.Left+(float)bar.Width<(float)slide.Shapes["GC Wert "+(r+1)].Left;
      }
      Check(scale,label+" · Maßstab, Richtung und Spaltenabstand");
    }
  }

  internal static int Run(string directory)=>OfficeFixture.Verify(suite=>Run(suite,directory));
  private static int Run(OfficeFixture suite,string directory)
  {
    string root=Path.GetFullPath(directory);
    if(Directory.Exists(root) || File.Exists(root) || root.StartsWith(@"\\") || Process.GetProcessesByName("POWERPNT").Length>0)
      throw new InvalidOperationException("Freie PowerPoint-Instanz und neuer lokaler Ordner erforderlich");
    Directory.CreateDirectory(root);
    var energy=Selection.Read(new object[,]{{"Energieträger","2024 · Mrd. kWh","2025 · Mrd. kWh (vorläufig)"},
      {"Kohle",97.3,96.8},{"Erdgas",64.1,70.6},{"Windkraft",136.3,131.3},{"Biogas",28.2,27.4},
      {"Photovoltaik",59.7,70.1},{"Wasserkraft",20.4,15.8}},"A5:C11")!;
    var shares=Selection.Read(new object[,]{{"Anteil am Budget","2024 · %","2025 · %"},
      {"Planung",.14,.20},{"Fertigung",.65,.59},{"Logistik",.21,.21}},"A1:C4",true)!;
    dynamic ppt=suite.Open("PowerPoint");
    if((int)ppt.Presentations.Count!=0)throw new Exception("PowerPoint belegt");
    dynamic? deck=null;
    try
    {
      foreach(var (title,style,grid) in new[]{
        ("Mengen",new Design(Look.Editorial),energy),("Anteile",new Design(Look.Studio),shares),
        ("Standard",Design.Default,energy)})
      {
        var plan=ParallelPlan.Prepare(WorkInput.FromOffice(grid,style)!,default);
        var work=plan.Items.Single(i=>i.Pages!=null);
        string prefix=Path.Combine(root,title),file=prefix+".pptx";
        ParallelDocuments.SaveNew(file,work,ParallelDocuments.Build(work,style,""));
        deck=ppt.Presentations.Open(file,-1,0,0);
        Inspect((object)deck,1,work,prefix);
        deck.Close();deck=null;
      }
      foreach(var (name,grid) in new[]{("Vorlage",energy),("Budget",shares)})
      {
        var plan=ParallelPlan.Prepare(WorkInput.FromOffice(grid,Design.Default)!,default);
        var work=plan.Items.Single(i=>i.Pages!=null);
        string prefix=Path.Combine(root,name),file=prefix+".pptx";
        deck=ppt.Presentations.Add(-1);
        deck.PageSetup.SlideWidth=720;
        deck.PageSetup.SlideHeight=540;
        deck.Slides.Add(1,12);
        deck.SlideMaster.Background.Fill.Solid();
        deck.SlideMaster.Background.Fill.ForeColor.RGB=0x33231E;
        deck.SlideMaster.Theme.ThemeColorScheme.Colors(5).RGB=0x4C2927;
        deck.SlideMaster.Theme.ThemeColorScheme.Colors(6).RGB=0x3458D6;
        deck.SlideMaster.Shapes.Title.Left=65;
        deck.Windows[1].View.GotoSlide(1);
        var window=OfficeWindow.Inspect(Process.GetProcessesByName("POWERPNT").Single().MainWindowHandle)!;
        FieldEnergy.Front(window);
        using(var focus=new FieldSlides.Monitor(window.Handle))
        {
          uint clipboard=GetClipboardSequenceNumber();
          var placement=new SlidePlacement();
          long id=placement.Reset();
          var review=placement.Show(id,SlideAnchor.Capture(window,1),SlideReview.Prepare(plan),Design.Default)!;
          if(!placement.Claim(id,review))throw new Exception("Freigabe fehlt");
          placement.Insert(id,review,()=>OfficeWindow.GetForegroundWindow()==window.Handle);
          Check(focus.Switches==0 && clipboard==GetClipboardSequenceNumber() &&
            (int)deck.Windows[1].View.Slide.SlideIndex==1,name+" · keine Fokus- oder Auswahländerung");
        }
        deck.SaveAs(file,24);
        deck.Close();deck=null;
        deck=ppt.Presentations.Open(file,-1,0,0);
        Inspect((object)deck,2,work,prefix);
        Check(Math.Abs((float)deck.Slides[2].Shapes["GC Titel"].Left-65)<.1 &&
          (int)deck.Slides[2].Background.Fill.ForeColor.RGB==0x33231E,name+" · Mastereinzug und Hintergrund");
        deck.Close();deck=null;
      }
      return failed==0?0:2;
    }
    finally
    {
      if(deck!=null){deck.Saved=-1;deck.Close();}
    }
  }
}
