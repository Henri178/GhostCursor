using GhostCursor;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows.Threading;

// Real, disposable presentation. No global input, clipboard reads or user documents.
internal static class FieldSlides
{
  [DllImport("user32.dll")] private static extern uint GetClipboardSequenceNumber();
  [DllImport("user32.dll")] private static extern bool SetForegroundWindow(nint hwnd);
  private delegate void EventProc(nint hook,uint ev,nint hwnd,int obj,int child,uint tid,uint time);
  [DllImport("user32.dll")] private static extern nint SetWinEventHook(uint first,uint last,nint mod,EventProc callback,uint pid,uint tid,uint flags);
  [DllImport("user32.dll")] private static extern bool UnhookWinEvent(nint hook);
  internal sealed class Monitor : IDisposable
  {
    private readonly Thread thread;
    private Dispatcher? dispatcher;
    private int lost;
    internal int Switches=>Volatile.Read(ref lost);
    internal Monitor(nint hwnd)
    {
      using var ready=new ManualResetEventSlim();
      thread=new Thread(()=>
      {
        EventProc callback=(_,_,window,_,_,_,_)=>{ if(window!=hwnd)Interlocked.Increment(ref lost); };
        nint hook=SetWinEventHook(3,3,0,callback,0,0,0);
        if(hook!=0)dispatcher=Dispatcher.CurrentDispatcher;
        ready.Set();
        if(hook==0)return;
        try { Dispatcher.Run(); }
        finally { UnhookWinEvent(hook);GC.KeepAlive(callback); }
      }) { IsBackground=true };
      thread.Start();ready.Wait();
      if(dispatcher==null)throw new Exception("No foreground event monitor");
    }
    public void Dispose()
    {
      dispatcher!.BeginInvokeShutdown(DispatcherPriority.Background);
      thread.Join();
    }
  }

  internal static int Run(string directory)=>OfficeFixture.Verify(suite=>Run(suite,directory));
  private static int Run(OfficeFixture suite,string directory)
  {
    if(Directory.Exists(directory))throw new IOException("Use a new folder");
    if(Process.GetProcessesByName("POWERPNT").Length!=0)throw new Exception("Close PowerPoint before testing");
    Directory.CreateDirectory(directory);
    var results=new Dictionary<string,bool>();
    void Test(string name,bool ok)
    {
      results.Add(name,ok);
      Console.WriteLine((ok?"OK ":"FAIL ")+name);
    }
    string PathFor(string name)=>Path.GetFullPath(Path.Combine(directory,name));
    dynamic app=suite.Open("PowerPoint");
    dynamic? deck=null;
    try
    {
      if((int)app.Presentations.Count!=0)throw new Exception("PowerPoint busy");
      deck=app.Presentations.Add(-1);
      dynamic win=deck.Windows[1];
      dynamic slides=deck.Slides;
      var ids=new List<int>();
      for(int i=1;i<=20;i++)
      {
        dynamic slide=slides.Add(i,12);
        ids.Add((int)slide.SlideID);
        dynamic box=slide.Shapes.AddTextbox(1,60,60,650,80);
        box.TextFrame.TextRange.Text=i==5?"Windenergie im Vergleich":$"Kapitel {i} im Energiebericht";
      }
      win.Activate();
      nint h=Process.GetProcessesByName("POWERPNT").Single().MainWindowHandle;
      if(h==0)throw new Exception("Missing window");
      SetForegroundWindow(h);
      bool Active()=>OfficeWindow.GetForegroundWindow()==h;
      if(!SpinWait.SpinUntil(Active,600))
      {
        var element=System.Windows.Automation.AutomationElement.FromHandle(h);
        if(element.Current.ClassName!="PPTFrameClass" || element.Current.ProcessId!=OfficeWindow.Inspect(h)?.Pid)
          throw new Exception("Wrong window");
        element.SetFocus();
      }
      if(!SpinWait.SpinUntil(Active,4000))throw new Exception("Window inactive");
      var data=new Selection(["Kohle","Erdgas","Windkraft","Biogas","Photovoltaik","Wasserkraft"],
        ["2024 · Mrd. kWh","2025 · Mrd. kWh (vorläufig)"],
        new double[,]{{97.3,96.8},{64.1,70.6},{136.3,131.3},{28.2,27.4},{59.7,70.1},{20.4,15.8}},
        false,false,"B6:C11"){Category="Energieträger"};
      var draft=Storyboard.Prepare([PlanningChecks.Example with {Text=
        "Solarenergie im Jahresvergleich. Photovoltaik legte um 10,4 Mrd. kWh zu. Windenergie im Jahresvergleich. Windkraft verlor 5,0 Mrd. kWh."}],Design.Default)!;
      foreach(string task in new[]{"Text","Serie","Diagramm","Linie","Säulen"})
      {
        win.View.GotoSlide((int)slides.FindBySlideID(ids[4]).SlideIndex);
        dynamic box=slides.FindBySlideID(ids[4]).Shapes[1];
        box.TextFrame.TextRange.Characters(1,11).Select();
        Thread.Sleep(150);
        var target=OfficeWindow.Inspect(h)?.Target()??throw new Exception("No destination");
        if(!Active() || target.Id!=ids[4] || (int)win.Selection.Type!=3)throw new Exception("No active text");
        string selected=win.Selection.TextRange.Text;
        int original=slides.Count;
        uint clipboard=GetClipboardSequenceNumber();
        using var watch=new Monitor(h);
        if(task=="Text")Writer.InsertText(target,new(TaskKind.Slides,"Ausblick","Wind und Sonne\nVergleich der Energieträger"),Active);
        if(task=="Serie")Storyboard.Insert(target,draft,Design.Default,Active);
        if(task=="Diagramm")Writer.ApplyData(target,data,Idea.Bar,Active,Design.Default);
        if(task=="Linie")Writer.ApplyData(target,data,Idea.Line,Active,new(Look.Editorial));
        if(task=="Säulen")Writer.ApplyData(target,data,Idea.Column,Active,new(Look.Studio));
        Thread.Sleep(240);
        Test(task+" / Fenster durchgehend aktiv",Active() && watch.Switches==0);
        Test(task+" / Zwischenablage",clipboard==GetClipboardSequenceNumber());
        Test(task+" / aktuelle Folie",(int)win.View.Slide.SlideID==ids[4]);
        Test(task+" / markierter Text",(int)win.Selection.Type==3 && (string)win.Selection.TextRange.Text==selected &&
          (int)win.Selection.TextRange.Start==1);
        Test(task+" / Einfügen",(int)slides.Count==original+(task=="Serie"?draft.Pages!.Length:1));
        if(task=="Diagramm")slides[target.Index+1].Export(PathFor("Diagramm.png"),"PNG",1200,675);
      }
      win.View.GotoSlide(2);
      var anchor=OfficeWindow.Inspect(h)!.Target()!;
      int before=slides.Count;
      bool changed=false;
      bool ContinueEditing()
      {
        if(!changed && (int)slides.Count>before)
        {
          // Interleave a human operation between two writes, without keystrokes.
          changed=true;
          dynamic other=slides.FindBySlideID(ids[14]);
          win.View.GotoSlide((int)other.SlideIndex);
          other.Shapes[1].TextFrame.TextRange.InsertAfter(" – redigiert");
          other.Shapes[1].TextFrame.TextRange.Characters(1,7).Select();
        }
        return Active();
      }
      using(var watch=new Monitor(h))
      {
        uint sequence=GetClipboardSequenceNumber();
        Storyboard.Insert(anchor,draft,Design.Default,ContinueEditing);
        Thread.Sleep(180);
        Test("Serienziel bleibt Folie 2",changed && (int)slides[2].SlideID==ids[1] &&
          (int)slides[5].SlideID==ids[2] && (string)slides[3].Shapes[3].TextFrame.TextRange.Text==draft.Pages![0].Heading);
        Test("Redaktion auf anderer Folie bleibt aktiv",(int)win.View.Slide.SlideID==ids[14] &&
          (int)win.Selection.Type==3 && (string)win.Selection.TextRange.Text=="Kapitel" &&
          (string)win.View.Slide.Shapes[1].TextFrame.TextRange.Text=="Kapitel 15 im Energiebericht – redigiert");
        Test("Serienwechsel ohne Fremdfenster und Kopieren",Active() && watch.Switches==0 && sequence==GetClipboardSequenceNumber());
      }
      win.View.GotoSlide(1);
      // A second STA connects independently to the same live document window.
      // Keep inserting text on an existing slide while the writer builds five
      // new slides. No SendKeys, background document or second PowerPoint.
      var parallel=OfficeWindow.Inspect(h)!.Target()!;
      var fivePages=draft with { Pages=Enumerable.Range(1,5).Select(i=>new SlidePage(Tool.Excel,
        $"Energiebericht · Analyse {i}",["Jahresvergleich","Werte für 2025 vorläufig","Quelle · Destatis, Mitteilung 073"])).ToArray() };
      var placements=new SlidePlacement();
      long token=placements.Reset();
      var pinned=placements.Show(token,SlideAnchor.Capture(parallel.Window,0),fivePages,Design.Default)!;
      win.View.GotoSlide(8);
      Test("Einfügestelle bleibt beim Weiterarbeiten hinter Folie 1",
        (int)win.View.Slide.SlideID!=parallel.Id && pinned.Anchor.After.Id==parallel.Id && placements.Claim(token,pinned));
      using var ready=new ManualResetEventSlim();
      using var go=new ManualResetEventSlim();
      using var editing=new ManualResetEventSlim();
      using var done=new ManualResetEventSlim();
      int edits=0;
      Exception? failure=null;
      string[] words=[" Netz"," und"," Speicher"," gemeinsam"," betrachten.", " Quelle"," und"," Datenstand"," vor"," Freigabe"," prüfen."];
      before=slides.Count;
      var editor=new Thread(()=>
      {
        object? window=null;
        try
        {
          window=parallel.Window.Bind();
          dynamic other=window;
          if((string)other.Presentation.FullName!=parallel.Document)throw new Exception("Test window changed");
          dynamic page=other.Presentation.Slides.FindBySlideID(ids[16]);
          dynamic field=page.Shapes[1];
          ready.Set();
          if(!go.Wait(15000) || done.IsSet || !Active())return;
          other.View.GotoSlide((int)page.SlideIndex);
          field.Select();
          foreach(string word in words)
          {
            if(!Active() || (int)other.View.Slide.SlideID!=ids[16])throw new Exception("Editor was interrupted");
            field.TextFrame.TextRange.InsertAfter(word);
            if(!done.IsSet)Interlocked.Increment(ref edits);
            editing.Set();
            Thread.Sleep(18);
          }
        }
        catch(Exception e) { failure=e; }
        finally
        {
          ready.Set();
          editing.Set();
          if(window!=null)Marshal.ReleaseComObject(window);
        }
      }) { IsBackground=true };
      editor.SetApartmentState(ApartmentState.STA);
      using(var watch=new Monitor(h))
      {
        uint sequence=GetClipboardSequenceNumber();
        bool Writing()
        {
          if(!go.IsSet && (int)slides.Count>before)
          {
            go.Set();
            if(!editing.Wait(5000))return false;
          }
          return Active();
        }
        editor.Start();
        try
        {
          if(!ready.Wait(10000))throw new Exception("Editor not ready");
          placements.Insert(token,pinned,Writing);
        }
        finally
        {
          done.Set();
          go.Set();
          if(!editor.Join(10000))throw new Exception("Editor did not finish");
        }
        if(failure!=null)throw failure;
        Test("Freigabe verbraucht und Position bestätigt",!placements.Claim(token,pinned) &&
          (string)slides[2].Shapes[3].TextFrame.TextRange.Text==fivePages.Pages![0].Heading);
        Thread.Sleep(120);
        Console.WriteLine($"Zeitgleich eingetragene Textteile: {edits} von {words.Length}");
        Test("Zweiter Zugriff während der Einfügung",edits>=2 && (int)slides.Count==before+5);
        Test("Eigener Text ist vollständig und in Reihenfolge",
          (string)slides.FindBySlideID(ids[16]).Shapes[1].TextFrame.TextRange.Text==
          "Kapitel 17 im Energiebericht"+string.Concat(words));
        Test("Bearbeitete Form weiterhin ausgewählt",(int)win.View.Slide.SlideID==ids[16] && (int)win.Selection.Type==2 &&
          (int)win.Selection.ShapeRange[1].Id==(int)slides.FindBySlideID(ids[16]).Shapes[1].Id);
        Test("Zweiter Zugriff ohne Fokuswechsel oder Kopieren",Active() && watch.Switches==0 && sequence==GetClipboardSequenceNumber());
      }
      win.View.GotoSlide(1);
      var first=OfficeWindow.Inspect(h)!.Target()!;
      int initial=slides.Count;
      bool cancelled=false;
      try { Storyboard.Insert(first,draft,Design.Default,()=>Active() && (int)slides.Count==initial); }
      catch(InvalidOperationException) { cancelled=true; }
      Test("Abbruch entfernt nur die unberührte Ergänzung",cancelled && (int)slides.Count==initial);
      bool moved=false,kept=false;
      bool Reposition()
      {
        if(!moved && (int)slides.Count>initial && (int)slides[2].Shapes.Count>=3)
        {
          slides[2].Shapes[3].Left=147f;
          moved=true;
          return false;
        }
        return Active();
      }
      try { Storyboard.Insert(first,draft,Design.Default,Reposition); }
      catch(InvalidOperationException) { kept=true; }
      Test("Nur verschobener Titel überlebt den Abbruch",moved && kept && (int)slides.Count==initial+1 &&
        Math.Abs((float)slides[2].Shapes[3].Left-147f)<.1f);
      initial=(int)slides.Count;
      bool annotated=false,aborted=false;
      bool AddTextToRule()
      {
        if(!annotated && (int)slides.Count>initial && (int)slides[2].Shapes.Count>=3)
        {
          slides[2].Shapes[1].TextFrame.TextRange.Text="Eigener Hinweis";
          annotated=true;
          return false;
        }
        return Active();
      }
      try { Storyboard.Insert(first,draft,Design.Default,AddTextToRule); }
      catch(InvalidOperationException) { aborted=true; }
      Test("Eigener Text in einer Grafik bleibt beim Abbruch erhalten",annotated && aborted &&
        (int)slides.Count==initial+1 && (string)slides[2].Shapes[1].TextFrame.TextRange.Text=="Eigener Hinweis");
      void PreserveEdit(string title,Action<dynamic> edit,Func<dynamic,bool> keptEdit)
      {
        int size=slides.Count;
        bool changed=false,halted=false;
        bool ChangeSlide()
        {
          if(!changed && (int)slides.Count>size && (int)slides[2].Shapes.Count>=3)
          {
            edit(slides[2]);
            changed=true;
            return false;
          }
          return Active();
        }
        try { Storyboard.Insert(first,draft,Design.Default,ChangeSlide); }
        catch(InvalidOperationException) { halted=true; }
        Test(title,changed && halted && (int)slides.Count==size+1 && keptEdit(slides[2]));
      }
      PreserveEdit("Eigener Alternativtext bleibt erhalten",
        slide=>slide.Shapes[1].AlternativeText="Eigene Beschreibung",
        slide=>(string)slide.Shapes[1].AlternativeText=="Eigene Beschreibung");
      PreserveEdit("Eigene Vortragsnotiz bleibt erhalten",
        slide=>slide.NotesPage.Shapes.Placeholders[2].TextFrame.TextRange.Text="Frage zum Netzausbau",
        slide=>(string)slide.NotesPage.Shapes.Placeholders[2].TextFrame.TextRange.Text=="Frage zum Netzausbau");
      initial=(int)slides.Count;
      bool takeover=false,stopped=false;
      bool Adopt()
      {
        if(!takeover && (int)slides.Count>initial)
        {
          takeover=true;
          win.View.GotoSlide(2);
          slides[2].Shapes.AddTextbox(1,60,55,600,80).TextFrame.TextRange.Text="Eigene Ergänzung";
        }
        return Active();
      }
      try { Storyboard.Insert(first,draft,Design.Default,Adopt); }
      catch(InvalidOperationException) { stopped=true; }
      Test("Übernahme stoppt die Serie und erhält den eigenen Text",takeover && stopped &&
        (int)slides.Count==initial+1 && (int)slides[2].Shapes.Count==1 &&
        (string)slides[2].Shapes[1].TextFrame.TextRange.Text=="Eigene Ergänzung");
      deck.SaveAs(PathFor("Energiebericht.pptx"),24);
      deck.Close();deck=null;
      deck=app.Presentations.Open(PathFor("Energiebericht.pptx"),-1,0,0);
      slides=deck.Slides;
      int charts=0;
      for(int i=1;i<=(int)slides.Count;i++)
      {
        dynamic shape=slides[i].Shapes[1];
        if((int)shape.HasChart!=-1)continue;
        charts++;
        dynamic chart=shape.Chart;
        bool matches=(int)chart.SeriesCollection().Count==2 && (string)chart.ChartTitle.Text==data.Title;
        for(int j=0;j<2;j++)
        {
          dynamic series=chart.SeriesCollection(j+1);
          matches &= Writer.MatchesValues((Array)series.Values,data,j) && (string)series.Name==data.Keys[j] &&
            ((Array)series.XValues).Cast<object>().Select(x=>x.ToString()).SequenceEqual(data.Labels);
        }
        Test($"Diagramm {charts} nach erneutem Öffnen",matches);
      }
      Test("Alle ursprünglichen Folien erhalten",charts==3 && ids.All(id=>(int)slides.FindBySlideID(id).SlideID==id));
      return results.Values.All(v=>v)?0:2;
    }
    finally
    {
      if(deck!=null){deck.Saved=-1;deck.Close();}
      File.WriteAllText(PathFor("Pruefung.json"),JsonSerializer.Serialize(results));
    }
  }
}
