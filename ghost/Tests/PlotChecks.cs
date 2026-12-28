using GhostCursor;
using System.IO;
using System.IO.Compression;
using System.Xml.Linq;

internal static class PlotChecks
{
  private static WorkItem Deck(Selection data)=>ParallelPlan.Prepare(WorkInput.FromOffice(data,Design.Default)!,default)
    .Items.Single(item=>item.Pages!=null);

  private static XElement Page(WorkItem deck,int index=1)
  {
    using var file=new MemoryStream(ParallelDocuments.Build(deck,Design.Default,""));
    using var zip=new ZipArchive(file,ZipArchiveMode.Read);
    using var stream=zip.GetEntry($"ppt/slides/slide{index}.xml")!.Open();
    return XElement.Load(stream);
  }

  internal static void Run(Action<bool,string> check)
  {
    var data=Selection.Read(new object[,]{{"Testpark","2024 · MWh","2025 · MWh"},
      {"Nord",30d,44d},{"Süd",52d,48d},{"West",17d,20d}},"A1:C4")!;
    var deck=Deck(data);
    var page=Page(deck);
    var words=page.Descendants().Where(e=>e.Name.LocalName=="t").Select(e=>e.Value).ToArray();
    check(new[]{"2025 gegenüber 2024","Nord","Süd","West","+14,0 MWh","-4,0 MWh","+3,0 MWh","Größter Zuwachs",
      "Nord   +14,0 MWh","Größter Rückgang","Süd   -4,0 MWh",deck.Pages![0].Points[^1]}.All(words.Contains),
      "Jahresfolie zeigt alle Werte, mit Einheit und Extremwerten in eigenen Textfeldern");
    check(YearComparison.Describe(data with { Percent=true },Tool.Excel)==null,
      "Kein Vergleich in Prozentpunkten bei widersprüchlicher Mengeneinheit");
    var plot=deck.Pages![0].Plot!;
    check(plot.Origin==.5f && plot.Rows[0].Distance==.5f &&
      Math.Abs(plot.Rows[1].Distance+.5*4/14)<.00001 && Math.Abs(plot.Rows[2].Distance-.5*3/14)<.00001,
      "Geprüfte Differenzen werden proportional und mit Vorzeichen gezeichnet");
    check(deck.Pages[1].Plot!.Origin==0 && deck.Pages[1].Plot!.Rows[1].Distance==1 &&
      Math.Abs(deck.Pages[2].Plot!.Rows[1].Distance-48d/52)<.00001,"Gleicher Maßstab für beide Jahresfolien");
    static int Coordinate(XElement tree,string name,string element,string key)=>
      (int)tree.Descendants().Single(e=>e.Name.LocalName=="sp" &&
        e.Descendants().Any(n=>(string?)n.Attribute("name")=="GC "+name))
        .Descendants().Single(e=>e.Name.LocalName==element).Attribute(key)!;
    int X(string name)=>Coordinate(page,name,"off","x");
    int Width(string name)=>Coordinate(page,name,"ext","cx");
    int origin=X("Nulllinie")+Width("Nulllinie")/2;
    check(Math.Abs(X("Balken 1")-origin)<3 && Math.Abs(X("Balken 2")+Width("Balken 2")-origin)<3 &&
      Math.Abs((double)Width("Balken 2")/Width("Balken 1")-4d/14)<.00001 &&
      Math.Abs((double)Coordinate(Page(deck,3),"Balken 2","ext","cx")/
        Coordinate(Page(deck,2),"Balken 2","ext","cx")-48d/52)<.00001,
      "Exportierte Formen behalten die Nulllinie und den Maßstab");
    var percent=data with { Percent=true,Keys=["2024 · %","2025 · %"],
      Values=new double[,]{{.45,.50},{.37,.32},{.18,.18}} };
    var shares=Deck(percent);
    check(shares.Pages![0].Plot!.Rows.Select(row=>row.Value).SequenceEqual(
        new[]{"+5,0 Prozentpunkte","-5,0 Prozentpunkte","0,0 Prozentpunkte"}) &&
        !Page(shares).Descendants().Any(n=>(string?)n.Attribute("name")=="GC Balken 3"),
      "Null hat eine Beschriftung in Prozentpunkten und keinen falschen Balken");
    check(Deck(data with { Values=new double[,]{{10,10},{2,2},{3,3}} }).Pages![0].Plot==null &&
      Deck(data with { Values=new double[,]{{10,10.00001},{2,20},{3,3}} }).Pages![0].Plot==null,
      "Keine ausgedachten Balken bei unveränderten oder kaum sichtbaren Differenzen");
    check(Deck(data with { Keys=["2024 · Liter","2025 · Euro"] }).Pages!.All(p=>p.Plot==null) &&
      Deck(data with { Labels=["Nord","nord","West"] }).Pages!.All(p=>p.Plot==null) &&
      Deck(data with { Labels=["Nord","Süd","Standort mit deutlich längerer Bezeichnung"] }).Pages!.All(p=>p.Plot==null),
      "Uneinheitliche Reihen und zu lange oder mehrdeutige Kategorien behalten die Textfassung");
    var loss=Deck(Selection.Read(new object[,]{{"Ort","Bilanz"},{"A",-30d},{"B",-10d}},"A1:B3")!);
    check(loss.Pages![0].Plot!.Origin==1 && loss.Pages[0].Plot!.Rows[0].Distance==-1,
      "Rein negative Werte haben eine Nulllinie rechts");
    var pinned=ParallelPlan.Prepare(WorkInput.FromOffice(data,Design.Default)!,default);
    var copy=SlideReview.Prepare(pinned);
    data.Labels[0]="Anderer Ort";
    data.Values[0,0]=999;
    pinned.Items.Single(p=>p.Pages!=null).Pages![0].Points[0]="Spätere Änderung";
    check(copy.Pages![0].Plot!.Rows[0] is { Label:"Nord",Value:"+14,0 MWh" } &&
        copy.Pages[0].Points[0].Contains("Nord") && copy.Pages[1].Plot!.Rows[0].Value=="30",
      "Die geprüften Zahlen und Beschriftungen sind unabhängig von der Quelle");
    foreach(int paper in new[]{0xFFFFFF,0x382315,0x626262,0xE2BADC,0x181010})
      check(new[]{0xFAFAFA,0x090909,0x646363,0x387FD3,0x836312}.All(accent=>{
        int tinted=PlotLayout.Accent(paper,accent);
        return Storyboard.Ink(paper,tinted)==tinted;
      }),$"Kontrast der Grafik auf Hintergrund {paper:X6}");
  }
}
