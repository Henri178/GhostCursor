using GhostCursor;
using System.Windows.Automation;
using System.Windows.Controls;

internal static class PlacementChecks
{
  internal static void Run(Action<bool,string> check)
  {
    long time=1;
    var state=new SlidePlacement(()=>time);
    var plan=ParallelPlan.Prepare(new([new(Tool.Word,PlanningChecks.Example.Text)],Design.Default,TaskKind.Deck,true),default);
    var source=plan.Current;
    plan.Note="Abnahme durch das Projektteam";
    var draft=SlideReview.Prepare(plan);
    plan.Note="Nicht bestätigt";
    check(draft.Pages!.Length==3 && draft.Pages[^1].Points.Single()=="Abnahme durch das Projektteam",
      "Vorschau enthält nur den geprüften persönlichen Beitrag");
    plan.Begin(1);
    plan.Resolve(1,"Eine neue Fassung");
    plan.Choose(plan.Variant!);
    check(draft.Pages[0].Heading==source.Pages![0].Heading && draft.Pages[0].Points!=source.Pages[0].Points,
      "Nachgereichte Antwort ersetzt keine bestätigungsbereite Folie");
    var anchor=new SlideAnchor(new(new(0,0,0,"POWERPNT",""),"deck",12,2,1,true),20,13);
    var previous=state.Reset();
    var first=state.Show(previous,anchor,draft,Design.Default)!;
    long id=state.Reset();
    var current=state.Show(id,anchor with {NextId=14},draft,Design.Default)!;
    check(state.Show(previous,anchor,draft,Design.Default)==null && !state.Claim(previous,first) &&
      !state.Claim(id,first),"Überholte Vorschauen und Klicks verworfen");
    check(state.Claim(id,current) && !state.Claim(id,current),"Freigabe gegen Doppelklick geschützt");
    state.Reset();
    bool blocked=false;
    try{state.Insert(id,current,()=>throw new Exception("Stale operation reached desktop"));}
    catch(InvalidOperationException){blocked=true;}
    check(blocked,"Abbruch sperrt bereits eingereihte Einfügung");
    id=state.Reset();
    var late=state.Show(id,anchor,draft,Design.Default)!;
    time+=120000;
    check(!state.Claim(id,late),"Abgelaufene Einfügestelle erfordert erneute Prüfung");
    check(!state.Restore(state.Reset(),late),"Parken verlängert keine abgelaufene Folienfreigabe");
    id=state.Reset();
    var parked=state.Show(id,anchor,draft,Design.Default)!;
    var restored=state.Reset();
    time+=119999;
    check(state.Restore(restored,parked) && !state.Claim(id,parked) && state.Claim(restored,parked),
      "Geparkte Folien nur über die aktuelle Vorschau freigeben");
    bool expired=false;
    try { state.Insert(restored,parked,()=>{time++;return true;}); }
    catch(InvalidOperationException){ expired=true; }
    check(expired && !state.Restore(state.Reset(),parked),"Frist während der letzten Vordergrundprüfung abgelaufen");
    id=state.Reset();
    var used=state.Show(id,anchor,draft,Design.Default)!;
    check(state.Claim(id,used) && !state.Restore(state.Reset(),used),
      "Einmal bestätigte Folien lassen sich nicht erneut parken");
    var reservation=new ParkedSlides(source,new(anchor,draft,Design.Default,Environment.TickCount64+60000),
      plan,plan.Edition(source));
    check(reservation.Current(plan) && reservation.Label.Contains("nach Folie 2") &&
      !reservation.Current(ParallelChecks.Demo()),"Folienziel an Auftrag und Anker gebunden");
    var card=new Card(()=>{},()=>{},(_,_)=>{});
    try
    {
      void CheckProgress(string app)
      {
        var rows=card.Body.Children.OfType<DockPanel>().TakeLast(2).ToArray();
        var buttons=rows[1].Children.OfType<Button>().ToArray();
        card.OfficeProgress();
        check(!rows[0].IsEnabled && buttons[0].IsEnabled && !buttons[1].IsEnabled &&
          AutomationProperties.GetName(buttons[0])=="Einfügen stoppen" &&
          AutomationProperties.GetName(buttons[1])=="Einfügen läuft …",
          app+" · Übergabe sperrt erneute Freigabe und Parken, Stopp bleibt bedienbar");
        card.OfficeProgress(stopping:true);
        check(!buttons[0].IsEnabled && AutomationProperties.GetName(buttons[1])=="Stopp angefordert",
          app+" · Stopp wird sichtbar, keine zweite Bestätigung");
      }
      card.ReviewPlacement(reservation.Review,()=>{},()=>{},()=>{},_=>{});
      CheckProgress("PowerPoint");
      card.ReviewOutput("Excel · Plan · D2","Zelle füllen","Bericht",null,
        new(0,0,0,"EXCEL",""),()=>{},()=>{},()=>{},_=>{});
      CheckProgress("Excel");
    }
    finally {card.Close();}
    plan.Note="Spätere Ergänzung";
    plan.Note="Nicht bestätigt";
    check(!reservation.Current(plan),"Zurücksetzen einer Notiz erneuert kein geparktes Folienziel");
  }
}
