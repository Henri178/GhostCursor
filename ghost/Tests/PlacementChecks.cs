using GhostCursor;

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
  }
}
