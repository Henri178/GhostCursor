using GhostCursor;
using System.IO;

internal static class StudioChecks
{
  internal static void Run(Action<bool,string> check,Selection time,Selection comparison)
  {
    bool loaded=false;
    System.Windows.Threading.Dispatcher.CurrentDispatcher.InvokeAsync(()=>loaded=true);
    Writer.VerifyChart(()=>loaded,1500);
    check(loaded && Writer.MatchesValues(new double[]{13,27,21,33},time,0),
      "Verzögerte Diagrammdaten auf dem Office-Thread bestätigt");
    bool rejected=false;
    try { Writer.VerifyChart(()=>Writer.MatchesValues(new double[]{13,27,21,34},time,0),0); }
    catch(InvalidOperationException) { rejected=true; }
    check(rejected && !Writer.MatchesValues(Array.Empty<double>(),time,0),"Falsche Werte und leere Serien abgewiesen");
    var file = Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".json");
    try
    {
      var p = new Preferences(file);
      p.ChartChoice(time,Idea.Bar,true);
      var baseline = new Intent().Rank(time);
      check(p.Order(time,baseline).SequenceEqual(baseline),"Eine Ausnahme ändert den Standard nicht");
      p.ChartChoice(time,Idea.Bar,true);
      var restored = new Preferences(file);
      check(restored.Order(time,baseline)[0] == Idea.Bar && baseline[0] == Idea.Line,"Diagrammwahl nach Neustart");
      check(restored.Order(comparison,new Intent().Rank(comparison)).SequenceEqual(new Intent().Rank(comparison)),
        "Zeitverlauf unabhängig vom Vergleich");
      check(restored.Order(time,[Idea.Table]).SequenceEqual([Idea.Table]),"Keine ungeeignete Diagrammart ergänzen");
      check(!File.ReadAllText(file).Contains(time.Title),"Keine Diagrammdaten im Profil");
      restored.ChartChoice(time,Idea.Bar,false);
      check(restored.Order(time,baseline)[0] == Idea.Line,"Ablehnung korrigiert Vorhersage");
      for (int i=0;i<4;i++) p.Learn([Tool.Browser,Tool.Word],TaskKind.Brief,false,Topic.Research);
      check(p.Avoid([Tool.Browser,Tool.Word],TaskKind.Brief,Topic.Research) &&
        !p.Avoid([Tool.Browser,Tool.Word],TaskKind.Brief,Topic.Question),"Ablehnung nur für denselben Kontext");
    }
    finally { File.Delete(file); }

    check(Foreground.Category("ms-teams")==Tool.Chat && Foreground.Category("Figma")==Tool.Canvas &&
      Foreground.Category("Obsidian")==Tool.Notebook && Foreground.Category("unbekannt")==Tool.Other,
      "App-Gruppen unterscheiden");
    var browser = new Surface(1,1,1,Tool.Browser);
    var text = new Sample(browser,"Sommerkampagne für die Ausstellung. Format 1080 × 1350 px. Akzent #185D65. Bitte bis Freitag prüfen.");
    long clock=0;
    Proposal To(Tool tool)
    {
      var f = new Flow(new(),clock:()=>clock,design:new Design(Look.Editorial,3,true));
      var dest = new Surface(2,2,2,tool);
      f.Observe(browser,text); clock+=600; f.Observe(browser,text); f.Observe(dest,null);
      return f.Current ?? throw new Exception(tool.ToString());
    }
    var canvas=To(Tool.Canvas);
    var pref=new Preferences();
    for (int i=0;i<3;i++) pref.Learn([Tool.Browser,Tool.Canvas],TaskKind.Creative,true,Topic.Assignment);
    var prefetch=new Flow(pref,clock:()=>clock);
    prefetch.Observe(browser,text); clock+=600;prefetch.Observe(browser,text);
    var ready=prefetch.Anticipated;
    check(ready?.Kind==TaskKind.Creative && prefetch.Prediction?.Contains("Design")==true,"Briefing vor dem App-Wechsel vorbereitet");
    prefetch.Observe(canvas.Target,null);
    check(ReferenceEquals(prefetch.Current?.Options[0],ready),"Vorbereitetes Briefing direkt übernommen");
    prefetch.Observe(null,null);
    check(prefetch.Anticipated==null,"Vorbereitung nach unbekanntem Fenster gelöscht");
    check(canvas.Options[0].Kind==TaskKind.Creative && canvas.Options[0].Body.Contains("1080 × 1350") &&
      canvas.Options[0].Body.Contains("#185D65") && canvas.Options[0].Body.Contains("Georgia"),"Gestaltungsbriefing mit Format, Farbe und Schrift");
    check(To(Tool.Chat).Options[0].Kind==TaskKind.Message && !To(Tool.Chat).Options[0].Body.Contains("Mit freundlichen"),"Chat statt Mail");
    check(To(Tool.Notebook).Options[0].Kind==TaskKind.Tasks,"Aufgaben für Notiz-App");
    foreach(var tool in new[]{ Tool.Chat, Tool.Canvas, Tool.Notebook, Tool.Other })
    {
      var plan=To(tool);
      check(plan.Options.All(d=>!Panel.Assisted(plan,d) && !Panel.Assisted(plan with {Input=text with {Source=plan.Target},Target=browser},d)),
        "Zusätzliche Apps bleiben lokal · "+tool);
    }
  }
}
