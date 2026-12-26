using GhostCursor;

internal static class PlanningChecks
{
  internal const string Table="| Quartal | Umsatz |\n| --- | ---: |\n| Q1 | 12,5 |\n| Q2 | 28 |\n| Q3 | 19 |\n| Q4 | 34 |";
  internal static readonly Sample Example = new(new(1,1,1,Tool.Browser),
    "Nordlicht Projektbericht aus Berlin. Die Auslastung liegt bei 72 Prozent. Die zweite Phase beginnt im Mai. Die Abstimmung folgt am 8. Mai.");

  internal static void Run(Action<bool,string> check)
  {
    long t=0;
    var pref=new Preferences();
    void Vote(Tool[] route, TaskKind task,int n)
    {
      for (int i=0;i<n;++i) pref.Learn(route,task,true,Topic.Research);
    }
    Vote([Tool.Browser,Tool.Canvas],TaskKind.Creative,4);
    Vote([Tool.Browser,Tool.Notes,Tool.Chat],TaskKind.Message,2);
    var flow = new Flow(pref,clock:()=>t,join:true);
    void Hold(Sample s)
    {
      flow.Observe(s.Source,s); t+=600; flow.Observe(s.Source,s);
    }
    var chat=new Surface(3,3,3,Tool.Chat);
    var slides=new Surface(4,4,4,Tool.Slides);
    Hold(Example);
    check(flow.PreparedTargets.Keys.SequenceEqual([Tool.Canvas,Tool.Chat]),"Zwei wahrscheinliche Ziele vorab vorbereitet");
    flow.Observe(new(2,2,2,Tool.Notes),null);
    check(flow.PreparedTargets.Keys.SequenceEqual([Tool.Chat]),"Zwischenschritt verändert Vorhersage");
    var prepared = flow.Anticipated;
    flow.Observe(chat,null);
    check(prepared?.Kind==TaskKind.Message && ReferenceEquals(prepared,flow.Current?.Options[0]),"Zweiter Schritt verwendet vorbereitete Nachricht");
    flow.Clear();
    Vote([Tool.Browser,Tool.Chat],TaskKind.Message,2);
    Hold(Example);
    check(flow.Prediction==null,"Keine Rangbehauptung bei Gleichstand");
    flow.Observe(slides,null);
    var option=flow.Current!.Options.Single(d=>d.Kind==TaskKind.Deck);
    check(option.Pages![0].Metric=="72 %" && option.Pages[1].Metric==null &&
      new SlidePage(Tool.Word,"Ausblick",["Das Ziel liegt bei 80 Prozent."]).Metric==null &&
      new SlidePage(Tool.Word,"Vergleich",["Der Anteil liegt bei 72 bis 83 Prozent."]).Metric==null,
      "Einzelkennzahl betonen, Datum und Zielwert im Kontext lassen");
    check(option.Pages?.Length==2 && option.Body.Contains("8. Mai") && !Panel.Assisted(flow.Current,option),"Folienserie bleibt lokal und erhält Datumsangaben");
    flow.Finish(flow.Current,option,false);
    check(!flow.HasDeck && flow.PreparedTargets.Count==0 && flow.Current==null,"Verwerfen räumt Serien und Vorhersagen auf");
    flow.Clear(); Hold(Example);
    var other = new Sample(new(5,1,1,Tool.Browser),"Nordlicht Projektbericht aus Leipzig. Die Region plant im Juni 22 Termine.");
    Hold(other); flow.Observe(chat,null);
    var both=flow.Current!.Options.Single(d=>d.Kind==TaskKind.Combine);
    check(both.Body.Contains("72 Prozent") && both.Body.Contains("22 Termine") && flow.Current.Sources==2 &&
      !Panel.Assisted(flow.Current,both),"Zwei getrennte Browserfenster liefern lokale Chat-Zusammenfassung");
    flow.Observe(slides,null);
    var plan = flow.Current!;
    var series=plan.Options.Single(d=>d.Kind==TaskKind.Deck);
    check(series.Pages!.Length==2 && series.Body.Contains("Leipzig") && series.Body.Contains("Berlin"),"Folienserie ordnet Quellen einzeln zu");
    t+=44600;
    flow.Observe(slides,null);
    check(!flow.Valid(plan,series) && !flow.HasDeck && flow.Current!.Sources==1,"Verfall einer Quelle verwirft auch vorbereitete Serien");
    check(Storyboard.Prepare([Example with { Paths=["Datei"] }], Design.Default)==null &&
      Storyboard.Prepare([Example with { Text=Example.Text+" Passwort" }],Design.Default)==null,"Keine Dateipfade oder sensiblen Markierungen in Serien");
    check(!Context.Related(Example,other with {Source=Example.Source}),"Neumarkierung im selben Fenster wird nicht als zweite Quelle gezählt");
    flow.Clear();
    Hold(Example);
    flow.Observe(slides,null);
    var held=flow.Current!;
    t+=44000;
    check(!flow.Expire(held) && flow.Valid(held,held.Options.Last()),"Alternativen innerhalb der Frist verfügbar");
    t+=1001;
    check(flow.Expire(held) && !flow.HasInput && !flow.HasDeck && flow.PreparedTargets.Count==0,
      "Geöffnete Vorschau verlängert Speicherfrist nicht");
    Hold(other);
    check(flow.Expire(held) && flow.HasInput,"Verspätete Prüfung verwirft keine neue Auswahl");
    foreach(var hint in new[]{TaskKind.Deck,TaskKind.Creative,TaskKind.Message})
    {
      flow.Clear();
      flow.Answer(Example.Text,hint);
      flow.Observe(new(7,7,7,Tool.Opensky),null);
      var first=flow.Current!.Options[0];
      check(first.Kind==hint && !Panel.Assisted(flow.Current,first),"Lokale Aufbereitung vorhandener Analyse · "+hint);
    }
    check(Foreground.ListText(["Nur eine Zeile"])==null && Foreground.ListText(["Markierung","Markierung"])==null &&
      Foreground.ListText(["Abschluss","Passwort"])==null && Foreground.ListText(Enumerable.Range(1,9).Select(i=>"Text "+i).ToArray())==null,
      "Einzelne, doppelte, zu große und sensible Listen bleiben gesperrt");
    flow.Clear();
    flow.Answer(Table,TaskKind.Slides);
    flow.Observe(slides,null);
    var chart = flow.Current!;
    var line = chart.Options.Single(d=>d.Format==Idea.Line);
    check(chart.Options[0]==line && line.Grid is { Count:4, Series:1, Category:"Quartal" } data &&
      data.Values[0,0]==12.5 && data.Keys[0]=="Umsatz" && chart.Options.All(d=>!Panel.Assisted(chart,d)),
      "Opensky-Tabelle als lokale Zeitreihe mit vollständigen Überschriften");
    flow.Observe(new(8,8,8,Tool.Word),null);
    var word = flow.Current!;
    check(!flow.Valid(chart,line) && word.Options.Length==2 && word.Options[0].Format==Idea.Table &&
      word.Options[1].Body==Table && word.Options.All(d=>!Panel.Assisted(word,d)),
      "Word übernimmt Tabelle oder Original und verwirft den alten Diagrammvorschlag");
    flow.Observe(new(9,9,9,Tool.Notes),null);
    var text = flow.Current!;
    check(text.Tabular && !Panel.Assisted(text,text.Options.Single()) && text.Options[0].Body==Table,
      "Auch als reiner Text bleibt die Tabelle lokal");
    t+=45001;
    check(flow.Expire(text) && !flow.HasGrid,"Tabelle verfällt nach 45 Sekunden");
    var tsv = Example with { Text="Ort\tIst\tPlan\r\nNord\t-3.25 %\t2 %\r\nSüd\t0 %\t11 %" };
    Hold(tsv);
    flow.Observe(slides,null);
    check(flow.Current!.Options[0].Grid is {Percent:true,Series:2} pct && pct.Values[0,0]==-0.0325 &&
      pct.Values[1,1]==0.11 && !Context.Related(Example,tsv),"Zwei Prozentreihen mit negativem Wert aus Browsermarkierung");
    foreach (var bad in new[]{ Table+"\nQuelle",Table.Replace("Umsatz","=SUM(A1)"),Table.Replace("Q2","Q1"),
        Table.Replace("12,5","1,000"), Table.Replace("19","19.2"),Table.Replace("28","28 %"),
        Table.Replace("19",""),tsv.Text+"\t",tsv.Text.Replace("Nord","@Nord"),
        "Nr\tWert\n"+string.Join("\n",Enumerable.Range(1,12).Select(i=>$"A{i}\t{i}")) })
      check(TextTable.Read(Example with { Text=bad })==null && TextTable.LooksLikeTable(bad),
        "Mehrdeutige oder unvollständige Tabelle bleibt lokal und wird nicht umgerechnet");
  }
}
