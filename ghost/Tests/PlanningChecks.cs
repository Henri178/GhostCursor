using GhostCursor;

internal static class PlanningChecks
{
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
  }
}
