using GhostCursor;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;

internal static class Check
{
  static int count;
  static void Expect(bool yes, string label)
  {
    if (!yes) throw new Exception(label);
    Console.WriteLine($"OK {++count} {label}");
  }
  [STAThread]
  static int Main(string[] args)
  {
    if (args is ["--selection" or "--items" or "--field" or "--window-fixture" or "--field-source", ..])
      Console.OutputEncoding = new System.Text.UTF8Encoding(false);
    try
    {
      if(args is ["--editor-sample",var editorFolder])
      {
        var folder=new System.IO.DirectoryInfo(editorFolder);
        if(!string.Equals(folder.Parent?.FullName,System.IO.Path.TrimEndingDirectorySeparator(System.IO.Path.GetTempPath()),
          StringComparison.OrdinalIgnoreCase) ||
          !folder.Name.StartsWith("ghostcursor-editor-",StringComparison.Ordinal) || !folder.Exists ||
          folder.Attributes.HasFlag(System.IO.FileAttributes.ReparsePoint))return 2;
        var target=new EditorFile(System.IO.Path.Combine(folder.FullName,"GhostCursor - Bericht.txt"));
        var review=new TextReview(target,"Nord +14 MWh, Süd −4 MWh",Environment.TickCount64+10000);
        if(!review.Claim())return 2;
        review.Commit(()=>true);
        return 0;
      }
      if(args is ["--field-edge",var edgeFolder]) return FieldEdge.Run(edgeFolder);
      if(args is ["--field-source",var sourceFolder]) return FieldSource.Run(sourceFolder);
      if(args is ["--field-tables",var tablesFolder]) return FieldTables.Run(tablesFolder);
      if(args is ["--field-plots",var plotsFolder]) return FieldPlots.Run(plotsFolder);
      if(args is ["--field-chart",var chartFolder]) return FieldChart.Run(chartFolder);
      if(args is ["--office-browser",var browserOutput]) return BrowserOffice.Run(browserOutput);
      if(args is ["--browser-word",var browser] && int.TryParse(browser,out int ownerId) && ownerId>0)
        return BrowserWord.Run(ownerId);
      if(args is ["--field-parallel",var parallelFolder]) return FieldParallel.Run(parallelFolder,true);
      if(args is ["--field-workspace",var workFolder]) return FieldParallel.Run(workFolder,false);
      if(args is ["--field-windows",var windowsFolder]) return FieldWindows.Run(windowsFolder);
      if(args is ["--field-focus",var focusFolder]) return FieldWindows.Run(focusFolder,excelOnly:true);
      if(args is ["--field-workload",var loadFolder]) return FieldWindows.Run(loadFolder,excelOnly:true,repeat:true);
      if(args is ["--field-text",var textFolder]) return FieldText.Run(textFolder);
      if(args is ["--field-tour",var tourFolder]) return FieldTour.Run(tourFolder);
      if(args is ["--field-slides",var slidesFolder]) return FieldSlides.Run(slidesFolder);
      if(args is ["--field-mail",var mailFolder]) return FieldMail.Run(mailFolder);
      if(args is ["--field-energy",var outFolder]) return FieldEnergy.Run(outFolder);
      if(args is ["--field-review",var output,var child] && int.TryParse(child,out int testPid) && testPid>0)
        return FieldEnergy.Run(output,testPid);
      if(args is ["--edit-mail",var reviewFolder]) return ParallelChecks.EditMail(reviewFolder);
      if (args is ["--window-fixture", var panelId, var hostId, var hostWindow, var seconds])
        return WindowFixture.Run(int.Parse(panelId), int.Parse(hostId), nint.Parse(hostWindow), int.Parse(seconds));
      if (args is ["--selection" or "--items", var handle, var pid])
      {
        var sample = new Surface(nint.Parse(handle), int.Parse(pid), 0, Tool.Browser);
        using var fixture = WindowFixture.Open(sample.Pid, sample.Handle);
        Expect(OfficeWindow.GetForegroundWindow() == sample.Handle, "Testfenster aktiv");
        if (args[0] == "--items")
        {
          var list = sample with { Tool=Tool.Other };
          Expect(Foreground.SelectedItems(sample)==null,"Keine Listenerkennung im normalen Browsermodus");
          Expect(Foreground.SelectedItems(list with { Pid=0 })==null,"Fremder Prozess abgelehnt");
          Expect(Foreground.SelectedItems(list)=="Bildauswahl\nFarbstudie","Genau die zwei ausgewählten Listeneinträge");
          return 0;
        }
        Expect(Foreground.SelectedText(sample) == "GhostCursor Browser Test", "Chromium Textauswahl");
        return 0;
      }
      if (args is ["--field", var window, var processId])
      {
        var target = nint.Parse(window);
        using var owner = WindowFixture.Open(int.Parse(processId), target);
        Expect(OfficeWindow.GetForegroundWindow() == target, "Testfenster vor der Feldprüfung aktiv");
        var active = Foreground.Inspect(target, null, 0, true)!;
        Expect(active.Pid == owner.Id && active.Tool == Tool.Other, "Isoliertes Testfenster");
        var field = FieldTarget.Inspect(active) ?? throw new Exception("Leeres Feld fehlt");
        try { field.Fill("Abgelaufen",0,()=>false); throw new Exception("Ablauf ignoriert"); }
        catch (InvalidOperationException) { Expect(true, "Abgelaufener Entwurf gesperrt"); }
        try { (field with { Identity = "invalid" }).Fill("Falsches Feld",0,()=>true); throw new Exception("Ziel ignoriert"); }
        catch (InvalidOperationException) { Expect(true, "Andere Feldkennung gesperrt"); }
        var browserReview=new TextReview(new BrowserText(field),"GhostCursor Testfeld",Environment.TickCount64+10000);
        Expect(browserReview.Claim(),"Browser-Textvorschau freigegeben");
        browserReview.Commit(()=>true);
        Expect(FieldTarget.Inspect(active)==null, "Kein Überschreiben des Feldes");
        return 0;
      }
      var intent = new Intent();
      var x = Selection.Read(new object[,] { { "Quartal", "Umsatz" }, { "Q1", 13d }, { "Q2", 27d }, { "Q3", 21d }, { "Q4", 33d } }, "A1:B5")!;
      Expect(intent.Rank(x)[0] == Idea.Line, "Zeitreihe");
      Expect(x.Title == "Umsatz" && x.Count == 4 && x.Values[2, 0] == 21, "Spaltenkopf erhalten");
      var y = Selection.Read(new object[,] { { "Berlin", 9d }, { "Köln", -2d }, { "Hamburg", 22d } }, "A1:B3")!;
      Expect(intent.Rank(y)[0] == Idea.Column, "Vergleich");
      Expect(intent.Rank(y, true)[0] == Idea.Table, "Word-Tabelle");
      var z = Selection.Read(new object[,] { { "Norddeutschland", 19d }, { "Süddeutschland", 32d } }, "A1:B2")!;
      Expect(intent.Rank(z)[0] == Idea.Bar, "Lange Beschriftungen");
      Expect(Selection.Read(new object[,] { { 3d, 7d, 6d } }, "A1:C1")!.Count == 3, "Eine Zeile");
      Expect(Selection.Read(new object[,] { { 1d }, { null! }, { 2d } }, "A1:A3") == null, "Lücken nicht als Null ausgeben");
      Expect(Selection.Read(new object[,] { { 1d }, { double.NaN } }, "A1:A2") == null, "Nicht endliche Zahlen");
      Expect(Selection.Read(new object[,] { { "Eins" }, { "Zwei" } }, "A1:A2")!.Prose, "Stichpunkte");
      Expect(Selection.Read(new object[,] { { "Zeit", "X", "Y" }, { 2022d, 3d, 7d }, { 2023d, 6d, 4d } }, "A1:C3") is { Series: 2, Temporal: true }, "Jahre und mehrere Reihen");
      Expect(Selection.Read(new object[,] { { 1d, 2d, 3d, 4d, 5d, 6d, 7d } }, "A1:G1")?.Count == 7, "Breite Zeile");
      Expect(Selection.Read(new object[,] { { "Ort", "Wert" }, { "A", 5d }, { -2146826281, 8d } }, "A1:B3") == null, "Fehlercode als Beschriftung ablehnen");
      Expect(x.Format(0.0000123) == "1,23E-05" && (x with { Percent = true }).Format(.000001) == "0,0001 %", "Kleine Werte bleiben erhalten");
      Expect(Selection.Read(new object[,] { { "Tag", "Wert" }, { 45658d, 2d }, { 45659d, 4d } }, "A1:B3", false, true)?.Labels[0] == "01.01.2025", "Datumsachse");
      for (int i = 0; i < 4; i++) intent.Learn(x, Idea.Column);
      Expect(intent.Rank(x)[0] == Idea.Column, "Nutzerwahl ändert die Reihenfolge");
      ChartLearning(x);
      ProfileChecks.Run(Expect,args.Contains("--preview"));
      Simulate(x, y);
      LiveExcel(x);
      FlowChecks.Run(Expect);
      CalendarChecks.Run(Expect);
      JourneyChecks.Run(Expect);
      StudioChecks.Run(Expect,x,y);
      PlanningChecks.Run(Expect);
      ParallelChecks.Run(Expect,args.Contains("--artifacts"));
      PlacementChecks.Run(Expect);
      TargetChecks.Run(Expect);
      LiteratureChecks.Run(Expect);
      if(args.Contains("--parallel-demo")) ParallelChecks.Examples("../work/parallel-beispiel");
      if (args.Contains("--preview")) Panel.RenderSample(x, y);
      if (args.Contains("--office")) return OfficeFixture.Verify(suite=>{
        Real(suite,args.Contains("--timer"));
        return 0;
      });
      return 0;
    }
    catch (Exception e)
    {
      if (args is ["--window-fixture", ..]) Console.Error.WriteLine(e.Message);
      else Console.WriteLine(e);
      return 1;
    }
  }
  private sealed record Fixture(string Kind) : OfficeWindow(0, 0, 0, Kind, "")
  {
    internal Selection? Data;
    internal int Slide = 1;
    internal int Captures;
    internal Action? BeforeCapture;
    internal override Source? Capture(Source? expected = null)
    {
      Captures++;
      BeforeCapture?.Invoke();
      return Data == null ? null : new(this, "A", "B", Data);
    }
    internal override Destination? Target() => App switch
    {
      "POWERPNT" => new(this, "C", Slide, Slide, 0, false),
      "WINWORD" when Data == null => new(this, "D", 10, 0, 0, false),
      _ => null
    };
  }

  static void ChartLearning(Selection data)
  {
    Idea First(Preferences profile)
    {
      long now=0;
      var session=new Session(()=>now) {Choices=profile};
      for(int i=0;i<4;i++)session.RememberChart(data,Idea.Column);
      session.Observe(new Fixture("EXCEL"){Data=data});
      now+=280;
      session.Observe(new Fixture("POWERPNT"));
      return session.Current!.Options[0];
    }
    Expect(First(new(enabled:false))==Idea.Line,"Lernen aus verhindert auch das Umlernen der Diagramme im Arbeitsspeicher");
    Expect(First(new(enabled:true))==Idea.Column && First(new(enabled:false))==Idea.Line,
      "Eine freigegebene Diagrammwahl bleibt beim eigenen Lernprofil");
  }

  static void LiveExcel(Selection original)
  {
    long now = 0;
    var session = new Session(() => now);
    var excel = new Fixture("EXCEL");
    var deck = new Fixture("POWERPNT");
    var word = new Fixture("WINWORD");
    var changed = original with { Values = (double[,])original.Values.Clone() };
    changed.Values[0, 0]++;
    Suggestion Show(Fixture target)
    {
      excel.Data = original;
      excel.BeforeCapture = null;
      session.Observe(excel);
      now += 280;
      session.Observe(target);
      return session.Current ?? throw new Exception("Vorschau fehlt");
    }

    var plan = Show(deck);
    Expect(!plan.From.At("anderes Buch","B",original.Range) &&
      !plan.From.At("A","anderes Blatt",original.Range) && !plan.From.At("A","B","C1:D5"),
      "Neue Mappe, neues Blatt oder anderer Bereich sperrt die Prüfung");
    int captures = excel.Captures;
    now += 200;
    session.Observe(deck);
    Expect(excel.Captures == captures, "Keine Excel-Abfrage bei jedem Tick");
    excel.Data = changed;
    now += 1000;
    session.Observe(deck);
    Expect(!session.Prepared && session.Current == null && session.Pin(plan) == null,
      "Geänderter Einzelwert entfernt Vorschau auf unveränderter Folie");
    plan = Show(word);
    now += 1100;
    captures = excel.Captures;
    session.Observe(word);
    Expect(excel.Captures == captures + 1 && ReferenceEquals(plan, session.Current),
      "Unveränderte Quelle behält dieselbe Word-Vorschau");
    excel.Data = changed;
    Expect(session.Pin(plan) == null && !session.Prepared && session.Current == null,
      "Festhalten prüft auch innerhalb des Prüfintervalls");
    Show(deck);
    excel.BeforeCapture = () => throw new COMException("Excel beschäftigt");
    now += 1100;
    session.Observe(deck);
    Expect(!session.Prepared && session.Current == null, "Abgelehnte Quellenabfrage verwirft die Vorschau");
    Show(deck);
    now += 44000;
    excel.BeforeCapture = () => now += 1200;
    session.Observe(deck);
    Expect(!session.Prepared && session.Current == null, "Quelle läuft auch während der erneuten Abfrage ab");
    Show(deck);
    captures = excel.Captures;
    now += 45001;
    session.Observe(deck);
    Expect(!session.Prepared && excel.Captures == captures, "Keine Excel-Abfrage nach Ablauf der Vorschau");
    plan = Show(deck);
    var snapshot = session.Pin(plan);
    session.Clear();
    excel.Data = changed;
    captures = excel.Captures;
    now += 1200;
    session.Observe(deck);
    Expect(snapshot?.Data?.Same(original) == true && excel.Captures == captures,
      "Festgehaltene Momentaufnahme bleibt von der Live-Prüfung getrennt");
  }

  static void Simulate(Selection x, Selection y)
  {
    long now = 0;
    var state = new Session(() => now);
    var excel = new Fixture("EXCEL") { Data = x };
    var deck = new Fixture("POWERPNT");
    var word = new Fixture("WINWORD");
    state.Observe(excel);
    Expect(!state.Prepared, "Keine Vorschau während des Markierens");
    now += 280;
    state.Observe(excel);
    Expect(state.Prepared && state.Current == null, "Vorbereitung schon im Quellfenster");
    var pending=state.PendingSheet!;
    Expect(state.PinSheet(pending) is {AllowProvider:false,Data:not null},"Excel-Auswahl vor App-Wechsel nur lokal festhalten");
    excel.Data=y;
    Expect(state.PinSheet(pending)==null,"Geänderte Excel-Werte vor paralleler Vorbereitung abweisen");
    excel.Data=x;
    state.Observe(excel);
    now += 280;
    state.Switching();
    state.Observe(deck);
    var plan = state.Current!;
    Expect(plan.Image?.IsFrozen == true && plan.Options[0] == Idea.Line, "Vorschau nach kurzem Taskleistenwechsel");
    state.Observe(excel);
    Expect(state.Current == null, "Zielvorschlag im Quellfenster ausblenden");
    state.Observe(deck);
    Expect(ReferenceEquals(plan.Image, state.Current?.Image), "Vorbereitetes Bild wiederverwendet");
    state.Skip();
    now += 1300;
    state.Observe(deck);
    Expect(state.Current == null, "Verworfen bleibt verworfen");
    deck.Slide++;
    state.Observe(deck);
    Expect(state.Current?.To.Id == 2, "Neues Ziel erlaubt Vorschlag");
    plan = state.Current!;
    deck.Slide++;
    try { state.Commit(plan, Idea.Line, () => true); throw new Exception("Falsches Ziel"); }
    catch (InvalidOperationException e) { Expect(e.Message == "Auswahl oder Ziel geändert", "Zielkontrolle vor Einfügen"); }
    state.Observe(excel);
    now += 280;
    state.Observe(word);
    Expect(state.Current?.Options.Single() == Idea.Table, "Word erwartet Tabelle");
    word.Data = Selection.Bullets(["Ein Punkt", "Noch einer"], "Word");
    state.Observe(word);
    now += 280;
    state.Observe(deck);
    Expect(state.Current?.Options.Single() == Idea.Points, "Word-Auswahl ersetzt Excel-Kontext");
    now += 45001;
    state.Observe(deck);
    Expect(!state.Prepared && state.Current == null, "Abgelaufenen Kontext vergessen");
    excel.Data = y;
    state.Observe(excel);
    now += 280;
    state.Observe(excel);
    state.Observe(null);
    state.Observe(deck);
    Expect(!state.Prepared && state.Current == null, "Fremdes Fenster verwirft den Kontext");
  }

  static OfficeWindow Front(dynamic app, string label)
  {
    nint handle=label switch {
      "WINWORD"=>(nint)(int)app.ActiveWindow.Hwnd,
      "POWERPNT"=>Process.GetProcessesByName(label).Single().MainWindowHandle,
      "EXCEL"=>(nint)(int)app.Hwnd,
      _=>throw new InvalidOperationException()
    };
    var window=OfficeWindow.Inspect(handle);
    if(window==null || window.App!=label)throw new Exception("Testfenster nicht eindeutig");
    if(label=="POWERPNT" && ((int)app.Presentations.Count!=1 ||
      window.Target()?.Document!=(string)app.Presentations[1].FullName))throw new Exception("Testpräsentation nicht eindeutig");
    FieldEnergy.Front(window);
    return OfficeWindow.Inspect(handle)==window ? window : throw new Exception("Testfenster geändert");
  }
  static void Automatic(dynamic excel, dynamic sheet, dynamic ppt, dynamic deck, dynamic slide)
  {
    var application = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
    SynchronizationContext.SetSynchronizationContext(new System.Windows.Threading.DispatcherSynchronizationContext());
    var panel = new GhostCursor.Panel();
    var w = panel.Window;
    w.MoreApps = w.ListItems = w.Join = w.Automatic = true;
    w.SetAccount("");
    Expect(!w.MoreApps && !w.ListItems && !w.Join && !w.Automatic,
      "Kontowechsel setzt zusätzliche Quellen, Listenauswahl und Modellfreigabe zurück");
    w.Welcome();
    w.Show();
    var container = w.Body;
    IEnumerable<T> Elements<T>(DependencyObject root) where T : DependencyObject
    {
      if (root is T item) yield return item;
      for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(root); i++)
        foreach (var child in Elements<T>(System.Windows.Media.VisualTreeHelper.GetChild(root, i))) yield return child;
    }
    bool Has(string label) => Elements<System.Windows.Controls.TextBlock>(container).Any(t => t.Text.Contains(label));
    void Click(string name)
    {
      var button = Elements<System.Windows.Controls.Button>(container).Single(b => b.Content.ToString()!.Contains(name));
      button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
    }
    void WaitFor(string label, int seconds = 12)
    {
      var limit = Stopwatch.StartNew();
      while (!Has(label) && limit.Elapsed.TotalSeconds < seconds)
      {
        System.Windows.Threading.Dispatcher.CurrentDispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        Thread.Sleep(35);
      }
      Expect(Has(label), "Leiste · " + label + " · " + string.Join(" ", Elements<System.Windows.Controls.TextBlock>(container).Select(t => t.Text)));
    }
    try
    {
      Click("aktivieren");
      sheet.Range["A1:B5"].Select(); Front(excel, "EXCEL");
      WaitFor("Auswahl erkannt");
      deck.Windows[1].Activate(); Front(ppt, "POWERPNT");
      WaitFor("Umsatz");
      Expect((int)slide.Shapes.Count == 0, "Kein Schreiben vor Freigabe");
      Click("Säulen");
      WaitFor("Neue Folie nach Folie 1");
      w.Activate(); Click("Übernehmen");
      WaitFor("Eingefügt", 60);
      Expect((int)slide.Shapes.Count==0 && (int)deck.Slides.Count==2 && (int)deck.Slides[2].Shapes.Count==1 &&
        (int)deck.Slides[2].Shapes[1].Chart.ChartType==51,"Timer und UI erzeugen genau ein Säulendiagramm hinter der leeren Folie");
      // Some chart versions report a zero theme index even for an accent.
      // Test its effect against a deliberately non-default presentation.
      int accent = (int)deck.SlideMaster.Theme.ThemeColorScheme.Colors(5).RGB;
      int actual = (int)deck.Slides[2].Shapes[1].Chart.SeriesCollection(1).Format.Fill.ForeColor.RGB;
      Console.WriteLine($"Template {accent:X6}, chart {actual:X6}");
      Expect(accent == 0x7C309B && actual == accent,
        "Diagramm übernimmt die erste Akzentfarbe der PowerPoint-Vorlage");
      sheet.Range["A1:B5"].Select(); Front(excel, "EXCEL");
      WaitFor("Auswahl erkannt");
      deck.Windows[1].Activate(); Front(ppt, "POWERPNT");
      WaitFor("Umsatz");
      Click("Tabelle");
      WaitFor("PowerPoint · Folie 1");
      w.Activate(); Click("Übernehmen");
      // The button is clicked on this test card before the Office thread
      // can fill a whole table. A pause must invalidate the ongoing action.
      Click("Pause"); WaitFor("pausiert");
      Expect((int)slide.Shapes.Count==0 || ((int)slide.Shapes.Count==1 &&
        (string)slide.Shapes[1].Table.Cell(5,2).Shape.TextFrame.TextRange.Text==""),
        "Pause unterbricht einen laufenden Tabellenauftrag");
    }
    finally
    {
      w.Close();
      bool stopped=panel.WaitForOffice(5000);
      application.Shutdown();
      Expect(stopped,"Office-Thread der Leiste beendet");
    }
  }
  static void Real(OfficeFixture suite,bool timer)
  {
    foreach (string name in new[] { "POWERPNT", "EXCEL", "WINWORD" })
      if (Process.GetProcessesByName(name).Length!=0) throw new Exception("Office belegt. Keine bestehende Sitzung verwenden.");
    dynamic excel = suite.Open("Excel");
    dynamic? ppt = null, book = null, deck = null, word = null, doc = null;
    try
    {
      if ((int)excel.Workbooks.Count != 0) throw new Exception("Andere Arbeitsmappe geöffnet");
      book = excel.Workbooks.Add();
      excel.Visible = true;
      dynamic sheet = book.Worksheets[1];
      sheet.Range["A1:B5"].Value2 = new object[,] { { "Quartal", "Umsatz" }, { "Q1", 13d }, { "Q2", 27d }, { "Q3", 21d }, { "Q4", 33d } };
      ppt = suite.Open("PowerPoint");
      if ((int)ppt.Presentations.Count != 0) throw new Exception("Andere Präsentation geöffnet");
      deck = ppt.Presentations.Add(-1);
      dynamic slide = deck.Slides.Add(1, 12);
      if (timer)
      {
        deck.SlideMaster.Theme.ThemeColorScheme.Colors(5).RGB = 0x7C309B;
        Automatic((object)excel, (object)sheet, (object)ppt, (object)deck, (object)slide);
        return;
      }
      long now = 0;
      var session = new Session(() => now) { Style = new(Look.Editorial,3,true) };
      void FromExcel()
      {
        book.Activate(); sheet.Range["A1:B5"].Select();
        OfficeWindow first = Front(excel, "EXCEL");
        session.Observe(first); now += 300; session.Observe(first);
        Expect(session.Prepared && session.Current == null, "Excel-Auswahl erfasst");
      }
      OfficeWindow ToSlide()
      {
        deck.Windows[1].Activate();
        OfficeWindow dest = Front(ppt, "POWERPNT");
        session.Observe(dest);
        return dest;
      }
      FromExcel();
      var target = ToSlide();
      Expect(session.Current?.Options[0] == Idea.Line && (int)slide.Shapes.Count == 0, "Vorschlag ohne Prompt, Folie unverändert");
      var stale = session.Current!;
      session.Skip(); session.Observe(target);
      Expect(session.Current == null, "Verwerfen");
      now += 1200; session.Observe(target);
      Expect(session.Current == null, "Keine erneute Anzeige unmittelbar nach Ablehnung");
      session.Clear();
      FromExcel(); target = ToSlide();
      stale = session.Current ?? throw new Exception("Testvorschlag fehlt");
      sheet.Range["B3"].Value2 = 99d;
      try { session.Commit(stale, Idea.Line, () => true); throw new Exception("Alte Auswahl akzeptiert"); }
      catch (InvalidOperationException) { Expect((int)slide.Shapes.Count == 0, "Veränderte Quelle blockiert"); }
      sheet.Range["B3"].Value2 = 27d;
      FromExcel(); target = ToSlide();
      now += 45001;
      session.Observe(target);
      Expect(session.Current == null && !session.Prepared, "Ablauf nach 45 Sekunden");
      FromExcel(); target = ToSlide();
      stale = session.Current!;
      dynamic other = deck.Slides.Add(2, 12);
      deck.Windows[1].View.GotoSlide(2);
      try { session.Commit(stale, Idea.Line, () => true); throw new Exception("Falsche Folie akzeptiert"); }
      catch (InvalidOperationException) { Expect((int)other.Shapes.Count == 0 && (int)slide.Shapes.Count == 0, "Folie gewechselt"); }
      other.Delete();
      deck.Windows[1].View.GotoSlide(1);
      FromExcel(); target = ToSlide();
      var plan = session.Current!;
      session.Commit(plan, plan.Options[0], () => OfficeWindow.GetForegroundWindow() == target.Handle);
      Expect((int)slide.Shapes.Count==0 && (int)deck.Slides.Count==2 && (int)deck.Slides[2].Shapes.Count==1 &&
        (int)deck.Slides[2].Shapes[1].HasChart==-1 && (int)deck.Windows[1].View.Slide.SlideID==(int)slide.SlideID,
        "Bearbeitbares PowerPoint-Diagramm hinter unveränderter aktiver Folie");
      dynamic chart = deck.Slides[2].Shapes[1].Chart;
      Expect((int)chart.ChartType == 65 && (int)chart.SeriesCollection(1).Points().Count == 4, "Linie und vier Werte");
      Expect((string)chart.ChartTitle.Text == "Umsatz", "Originalüberschrift");
      Expect((int)chart.SeriesCollection(1).Format.Line.ForeColor.RGB == session.Style.Palette[0],
        "Editorial-Farbe im bearbeitbaren Diagramm");
      Expect((double)sheet.Range["B3"].Value2 == 27d && session.Current == null, "Quelle unverändert und Vorschlag verbraucht");
      deck.Windows[1].View.GotoSlide(2);
      FromExcel(); target = ToSlide();
      Expect(session.Current!.To.NewSlide, "Belegte Folie schützen");
      session.Commit(session.Current!, Idea.Table, () => OfficeWindow.GetForegroundWindow() == target.Handle);
      Expect((int)deck.Slides.Count == 3 && (string)deck.Slides[3].Shapes[1].Table.Cell(3, 2).Shape.TextFrame.TextRange.Text == "27", "Neue Folie mit Tabelle");
      dynamic table = deck.Slides[3].Shapes[1].Table;
      Expect((int)table.Cell(1,1).Shape.Fill.ForeColor.RGB == session.Style.Palette[0] &&
        (int)table.Cell(3,2).Shape.TextFrame.TextRange.ParagraphFormat.Alignment == 3,
        "PowerPoint-Kopfzeile und rechtsbündige Werte");
      word = suite.Open("Word");
      if ((int)word.Documents.Count != 0) throw new Exception("Anderes Dokument geöffnet");
      doc = word.Documents.Add();
      word.Visible = true;
      FromExcel(); doc.Activate();
      OfficeWindow destination = Front(word, "WINWORD");
      session.Observe(destination);
      Expect(session.Current?.Options[0] == Idea.Table, "Word erkennt Daten");
      session.Commit(session.Current!, Idea.Table, () => OfficeWindow.GetForegroundWindow() == destination.Handle);
      Expect((int)doc.Tables.Count == 1 && ((string)doc.Tables[1].Cell(3, 2).Range.Text).StartsWith("27"), "Editierbare Tabelle in Word");
      Expect((int)doc.Tables[1].Cell(1,1).Shading.BackgroundPatternColor == session.Style.Palette[0] &&
        (int)doc.Tables[1].Cell(3,2).Range.ParagraphFormat.Alignment == 2,
        "Word-Kopfzeile und rechtsbündige Werte");
      doc.Close(0);
      doc = null;
      doc = word.Documents.Add();
      doc.Activate();
      OfficeWindow toWord = Front(word, "WINWORD");
      var note = new Draft(TaskKind.Brief,"Kurzfassung","Die Daten sind erfasst.");
      Writer.InsertText(toWord.Target()!,note,()=>OfficeWindow.GetForegroundWindow()==toWord.Handle);
      Expect(((string)doc.Content.Text).Contains(note.Body),"Textentwurf nach Word");
      doc.Content.Text = "Umsatz steigt\rKosten sinken";
      doc.Content.Select();
      var wordSource = Front(word, "WINWORD");
      session.Observe(wordSource); now += 300; session.Observe(wordSource);
      Expect(session.Prepared, "Word-Auswahl vorbereitet");
      // The writer now leaves the editor on its original slide. Navigate
      // explicitly to the next test's anchor, as the user would.
      deck.Windows[1].View.GotoSlide(3);
      target = ToSlide();
      Expect(session.Current?.Options.Single() == Idea.Points, "Stichpunkt-Vorschlag");
      session.Commit(session.Current!, Idea.Points, () => OfficeWindow.GetForegroundWindow() == target.Handle);
      string points = deck.Slides[4].Shapes[1].TextFrame.TextRange.Text;
      Expect(points.Contains("Umsatz steigt") && points.Contains("Kosten sinken"), "Word nach PowerPoint");
      deck.Windows[1].View.GotoSlide(4);
      var slideText = new Draft(TaskKind.Slides,"Entwurf","• Drei Vorschläge\n• Freigabe am Freitag");
      Writer.InsertText(target.Target()!, slideText,()=>OfficeWindow.GetForegroundWindow()==target.Handle, new Design(Look.Studio));
      Expect((int)deck.Slides.Count == 5 && ((string)deck.Slides[5].Shapes[1].TextFrame.TextRange.Text).Contains("Freitag"),"Mehrzeiliger KI-Entwurf als Folie");
      dynamic lead = deck.Slides[5].Shapes[1].TextFrame.TextRange.Paragraphs(1,1);
      Expect((int)lead.Font.Color.RGB == new Design(Look.Studio).Palette[0] && (int)lead.ParagraphFormat.Bullet.Visible == 0,
        "Studio-Folie mit hervorgehobener erster Aussage");
      var storyboard = Storyboard.Prepare([PlanningChecks.Example],Design.Default)!;
      deck.Windows[1].View.GotoSlide(5);
      var before = target.Target()!;
      int attempts = 0;
      try
      {
        Storyboard.Insert(before,storyboard,Design.Default,()=>++attempts < 3);
        throw new Exception("Abbruch ignoriert");
      }
      catch (InvalidOperationException) when (attempts == 3) { }
      Expect((int)deck.Slides.Count == 5 && (int)deck.Slides[5].SlideID == before.Id,
        "Abgebrochene Folienserie hinterlässt keine neue Folie");
      deck.Windows[1].View.GotoSlide(5);
      target=Front(ppt,"POWERPNT");
      Storyboard.Insert(target.Target()!,storyboard,Design.Default,()=>OfficeWindow.GetForegroundWindow()==target.Handle);
      Expect((int)deck.Slides.Count == 7 && (int)deck.Slides[5].SlideID == before.Id &&
        ((string)deck.Slides[6].Shapes[3].TextFrame.TextRange.Text).Contains("Berlin") &&
        ((string)deck.Slides[7].Shapes[5].TextFrame.TextRange.Text).Contains("8. Mai"),
        "Bearbeitbare Folienserie in der richtigen Reihenfolge");
      deck.Slides[6].Export(System.IO.Path.GetFullPath("../work/ghost-real-slide.png"),"PNG",960,540);
      var reply = new Flow(new());
      deck.Windows[1].View.GotoSlide(7);
      reply.Answer(PlanningChecks.Table);
      reply.Observe(new(target.Handle,target.Pid,target.Started,Tool.Slides),null,target.Target());
      var candidate = reply.Current!;
      var draft = candidate.Options.Single(d=>d.Format==Idea.Line);
      Expect(candidate.CanInsert(draft),"Tabelle aus Assistenten-Antwort für PowerPoint bereit");
      Writer.ApplyData(candidate.Office!,draft.Grid!,Idea.Line,
        ()=>reply.Valid(candidate,draft) && OfficeWindow.GetForegroundWindow()==target.Handle,Design.Default);
      dynamic result = deck.Slides[candidate.Office!.Index+1].Shapes[1].Chart;
      Expect((int)deck.Slides.Count==8 && Writer.MatchesValues((Array)result.SeriesCollection(1).Values,draft.Grid!,0) &&
        (string)result.SeriesCollection(1).Name=="Umsatz","Antwort als bearbeitbares Diagramm mit allen Werten und Reihennamen");
      doc.Close(0);
      doc=null;
      doc=word.Documents.Add();
      doc.Activate();
      OfficeWindow wordDest=Front(word,"WINWORD");
      reply.Observe(new(wordDest.Handle,wordDest.Pid,wordDest.Started,Tool.Word),null,wordDest.Target());
      var tablePlan=reply.Current!;
      var tableDraft=tablePlan.Options[0];
      Writer.ApplyData(tablePlan.Office!,tableDraft.Grid!,Idea.Table,
        ()=>reply.Valid(tablePlan,tableDraft) && OfficeWindow.GetForegroundWindow()==wordDest.Handle,Design.Default);
      Expect((int)doc.Tables[1].Rows.Count==5 &&
        ((string)doc.Tables[1].Cell(1,1).Range.Text).StartsWith("Quartal") &&
        ((string)doc.Tables[1].Cell(2,2).Range.Text).StartsWith("12,5"),"Antwort als Word-Tabelle mit Kategorie und Dezimalkomma");
    }
    catch (Exception failure)
    {
      Console.WriteLine("Office-Prüfung abgebrochen: " + failure.Message);
      throw;
    }
    finally
    {
      // A busy application must not prevent cleanup of independent fixtures.
      var errors = new List<Exception>();
      void CloseFixture(string name, Action close)
      {
        try { close(); }
        catch (COMException ex)
        {
          errors.Add(new InvalidOperationException(name + " hat die Freigabe der Testdatei abgelehnt.",ex));
        }
      }
      CloseFixture("Word", () => {
        if (doc != null) doc.Close(0);
      });
      CloseFixture("PowerPoint", () => {
        if (deck != null) { deck.Saved = -1; deck.Close(); }
      });
      CloseFixture("Excel", () => {
        if (book != null) book.Close(false);
      });
      if (errors.Count != 0) throw new AggregateException(errors);
    }
  }
}
