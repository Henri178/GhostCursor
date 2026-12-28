using GhostCursor;
using System.IO;
using System.IO.Compression;
using System.Xml.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

internal static class ParallelChecks
{
  [DllImport("user32.dll")] private static extern uint GetClipboardSequenceNumber();
  private static IEnumerable<TextBox> Editors(DependencyObject node)
  {
    if(node is TextBox box) yield return box;
    foreach(var item in LogicalTreeHelper.GetChildren(node).OfType<DependencyObject>())
      foreach(var child in Editors(item))yield return child;
  }
  private static void ConcurrentEditor(Action<bool,string> check)
  {
    var demo=Demo();
    demo.Begin(25);
    var card=new Card(()=>{},()=>{},(_,_)=>{});
    card.Studio(demo,"KI arbeitet im Hintergrund …");
    card.Measure(new Size(510,double.PositiveInfinity));
    card.Arrange(new Rect(0,0,510,card.DesiredSize.Height));
    card.UpdateLayout();
    var field=Editors(card.Body).Single(b=>AutomationProperties.GetName(b)=="Dein Beitrag zum Entwurf");
    field.Text="Wichtig für das Team";
    field.Select(8,3);
    var front=OfficeWindow.GetForegroundWindow();
    var clipboard=GetClipboardSequenceNumber();
    demo.Resolve(25,"Erste Aussage\nZweite Aussage");
    card.ParallelStatus("KI-Entwurf bereit");
    card.UpdateLayout();
    check(GetClipboardSequenceNumber()==clipboard && OfficeWindow.GetForegroundWindow()==front &&
      field.SelectionStart==8 && field.SelectionLength==3 && demo.Note=="Wichtig für das Team" &&
      ReferenceEquals(field,Editors(card.Body).Single(x=>!x.IsReadOnly)),"KI-Rückgabe lässt Feld, Auswahl, Vordergrund und Zwischenablage unverändert");
    check(demo.Variant?.Pages?.Length==1 && demo.Variant.Extension==".pptx","KI-Folienvariante bleibt bearbeitbar");
    card.Close();
  }
  // Replay a previously captured completion in the actual WPF editor.
  // No host, model call, keyboard injection or clipboard access.
  internal static int EditMail(string folder)
  {
    var original=File.ReadAllText(Path.Combine(folder,"Ergebnis.txt"));
    var revision=File.ReadAllText(Path.Combine(folder,"Redaktion.txt")).Trim();
    var text=File.ReadAllText(Path.Combine(folder,"Projektbrief.txt"));
    var plan=ParallelPlan.Prepare(new([new(Tool.Word,text)],new(Look.Editorial,3,false),TaskKind.Reply,true),default);
    int id=plan.Begin(1);
    if(!plan.Resolve(id,original) || plan.Variant==null)throw new Exception("No draft");
    plan.Choose(plan.Variant);
    var card=new Card(()=>{},()=>{},(_,_)=>{});
    card.Studio(plan,"KI-Entwurf bereit");
    TextBox Editor()=>Editors(card.Body).Single(b=>AutomationProperties.GetName(b)=="KI-Entwurf bearbeiten");
    Editor().Text=revision;
    plan.Follow(Tool.Slides);card.Studio(plan,"Folien");
    plan.Choose(plan.Variant);card.Studio(plan,"KI-Entwurf bereit");
    var edited=plan.ForExport;
    if(edited.Body.ReplaceLineEndings()!=revision.ReplaceLineEndings() || Editor().Text.ReplaceLineEndings()!=revision.ReplaceLineEndings()
      || plan.Variant.Body!=original || original==revision || revision.ReplaceLineEndings("\n").Length>1100)
      throw new Exception("Review lost, original changed or letter too long");
    var file=Path.Combine(folder,"Testeinladung.docx");
    ParallelDocuments.SaveNew(file,edited with {Name="Testeinladung"},ParallelDocuments.Build(
      edited with {Name="Testeinladung"},plan.Input.Style,""));
    card.Close();
    Console.WriteLine("OK Local edit survived tab switch and original stayed intact");
    return 0;
  }
  internal static ParallelPlan Demo() => ParallelPlan.Prepare(new([new(Tool.Browser,
    "Der Pilot erreicht zwölf Standorte. Die Auslastung liegt bei 72 Prozent. Im Mai beginnt die zweite Runde. Bitte die Rückmeldungen bis Freitag prüfen.")],
    new(Look.Editorial,3,true),TaskKind.Deck,true),default);

  private static void LocalEdits(Action<bool,string> check)
  {
    var plan=Demo();
    var other=Demo();
    var deck=plan.Current;
    plan.Revise("Das ist keine neue Folie.");
    check(!plan.CanRevise && plan.ForExport==deck,"Strukturierte Folien behalten die ursprünglichen Daten");
    plan.Follow(Tool.Mail);
    other.Follow(Tool.Mail);
    var mail=plan.Current;
    const string edited="Guten Morgen,\nbitte prüft den Jahresvergleich bis Donnerstag.";
    plan.Revise(edited);
    check(plan.CanRevise && plan.ForExport.Body==edited && mail.Body!=edited && other.ForExport.Body==mail.Body,
      "Lokale Mail im eigenen Auftrag bearbeiten, Original und Nachbarauftrag erhalten");
    plan.Begin(32);
    plan.Follow(Tool.Notes);
    var tasks=plan.Current;
    const string next="Den Messwert für Nord vor der Abgabe bestätigen.";
    plan.Revise(next);
    check(plan.ForExport.Body==next && tasks.Body!=next && plan.Resolve(32,"Eine andere Formulierung für das Team.") &&
      plan.ForExport.Body==next,"Verspätete KI-Fassung überschreibt keine lokale Korrektur");
    plan.Follow(Tool.Mail);
    check(plan.ForExport.Body==edited && plan.Variant?.Body=="Eine andere Formulierung für das Team.",
      "Überarbeitete Mail nach dem Wechsel erhalten");
    plan.Choose(plan.Variant!);
    plan.Revise("Zweite, bearbeitete Modellvariante.");
    plan.Follow(Tool.Mail);
    check(plan.ForExport.Body==edited && plan.Input.Sources[0].Text==other.Input.Sources[0].Text,
      "Bearbeitete KI-Fassung und Originalquelle getrennt von der lokalen Mail");
    plan.Choose(plan.Items.Single(i=>i.Name=="Original"));
    var original=plan.Current;
    plan.Revise(edited);
    check(!plan.CanRevise && plan.ForExport==original,"Original bleibt schreibgeschützt");
    plan.AddSources(new("Fundstellen",TaskKind.Brief,"Geprüfte Fundstelle"));
    plan.Choose(plan.Items[^1]);
    plan.Revise(edited);
    check(!plan.CanRevise && plan.ForExport.Body=="Geprüfte Fundstelle","Quellenbelege bleiben unverändert");
    plan.Follow(Tool.Mail);
    var card=new Card(()=>{},()=>{},(_,_)=>{});
    var job=new ParallelJob(1,plan,[]);
    card.Studio(plan,"Entwurf prüfen",[job]);
    var field=Editors(card.Body).Single(b=>AutomationProperties.GetName(b)=="Mail bearbeiten");
    field.Text="Neue Fassung.\r\nRückmeldung bis Freitag.";
    field.Select(2,4);
    card.ParallelStatus("Fundstellen bereit");
    check(field.SelectionStart==2 && field.SelectionLength==4 &&
      plan.ForExport.Body=="Neue Fassung.\nRückmeldung bis Freitag.",
      "WPF behält die bearbeitete Mail und die Auswahl bei später Statusänderung");
    var compare=LogicalTreeHelper.FindLogicalNode(card.Body,"CompareDraft") as Button
      ?? throw new Exception("Fassungsvergleich fehlt");
    compare.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    check(field.IsReadOnly && field.Text.ReplaceLineEndings("\n")==mail.Body.ReplaceLineEndings("\n") &&
      plan.ShowingOriginal && plan.ForExport==mail,"WPF zeigt und exportiert das schreibgeschützte Original");
    var originalVersion=plan.Edition(mail);
    plan.Revise("Versehentliche Eingabe während des Vergleichs.");
    compare.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    check(!field.IsReadOnly && !plan.ShowingOriginal && plan.ForExport.Body=="Neue Fassung.\nRückmeldung bis Freitag." &&
      field.Text.ReplaceLineEndings("\n")==plan.ForExport.Body && plan.Edition(mail)>originalVersion,
      "Eigene Fassung nach Vergleich wiederhergestellt");
    plan.Choose(other.Current);
    check(ReferenceEquals(mail,plan.Current),"Gleicher Text aus einem anderen Auftrag ersetzt keinen Entwurf");
    job.Discard();
    card.Close();
  }

  internal static void Examples(string directory)
  {
    Directory.CreateDirectory(directory);
    var demo=Demo();
    var files=new Dictionary<string,TaskKind>{
      ["Projektstand"]=TaskKind.Deck,["Begleitmail"]=TaskKind.Reply,["Aufgaben"]=TaskKind.Tasks};
    foreach(var (name,kind) in files)
    {
      var item=demo.Items.Single(x=>x.Kind==kind);
      string note=kind==TaskKind.Deck?"Den Zeitplan vor der Freigabe mit dem Team abstimmen.":"";
      ParallelDocuments.SaveNew(Path.Combine(directory,name+item.Extension),item,
        ParallelDocuments.Build(item,demo.Input.Style,note));
    }
  }

  internal static void Run(Action<bool,string> check,bool export)
  {
    PlotChecks.Run(check);
    var plan=Demo();
    ConcurrentEditor(check);
    LocalEdits(check);
    Tool? Next(string content)=>(plan.Input with {Sources=[new(Tool.Browser,content)]}).Next();
    check(Next("Die Folien mit einer Begleitmail verschicken.")==Tool.Mail &&
      Next("Für das Poster im Format 4:5 verwenden wir Blau.")==Tool.Canvas &&
      Next("Bitte keine E-Mail versenden.")==null,"Lokale Folgeziele für Versand und Gestaltung, keine Vermutung bei Verneinung");
    check(Foreground.Category("Krita")==Tool.Canvas && Foreground.Category("Mattermost")==Tool.Chat &&
      Foreground.Category("Typora")==Tool.Notebook,"Werkzeuge für Gestaltung, Nachrichten und Notizen lokal zugeordnet");
    var deck=plan.Current;
    check(deck.Extension==".pptx" && plan.Items.Any(x=>x.Kind==TaskKind.Reply && x.Body.Contains("Guten Tag")) &&
      plan.Items.Any(x=>x.Kind==TaskKind.Tasks && x.Body.Contains("Freitag")),"Parallele Folgeaufgaben und persönlicher Ton");
    plan.Begin(1);
    plan.Note="Eigene Ergänzung & Rückfragen <intern>";
    plan.Follow(Tool.Mail);
    var mail=plan.Current;
    check(mail.Kind==TaskKind.Reply && plan.Waiting==deck && !plan.Resolve(2,"Falscher Auftrag"),
      "Programmwechsel während der Bearbeitung, falsche Antwort verworfen");
    check(plan.Resolve(1,"Eine neue Fassung") && plan.Current==mail && plan.Variant?.Body=="Eine neue Fassung" &&
      plan.Note.StartsWith("Eigene") && !plan.Resolve(1,"Zu spät"),"Antwort überschreibt weder aktive Variante noch eigenen Beitrag");
    plan.Follow(Tool.Canvas);
    check(plan.Current.Body.Contains("Editorial") && plan.Current.Body.Contains("Georgia"),"Designbriefing übernimmt Projektstil");
    plan.Follow(Tool.Chat);
    check(plan.Current.Kind==TaskKind.Message,"Wechsel zu Chat wählt eine kurze Nachricht");
    var canceled=Demo();
    canceled.Begin(7);
    check(canceled.Resolve(7,null) && !canceled.Resolve(7,"Zu spät") && canceled.Variant==null,"Abbruch blockiert späte Antworten");
    canceled.Follow(Tool.Mail);
    canceled.Begin(8);
    canceled.Resolve(8,new string('X',1250));
    canceled.Choose(canceled.Variant!);
    canceled.Revise("Bitte prüft die Fassung mit öffentlichen Daten.");
    canceled.Follow(Tool.Slides);
    canceled.Choose(canceled.Variant!);
    check(canceled.ForExport.Body.StartsWith("Bitte prüft") && canceled.Variant!.Body.Length==1250,
      "Redigierte Mail bleibt über Tabwechsel erhalten, KI-Original bleibt separat");
    var rate=Selection.Read(new object[,]{{"Ort","2024","2025"},{"A",0.15,0.2},{"B",0.5,0.48}},"A1:C3",true)!;
    check(YearComparison.Describe(rate,Tool.Excel)!.Text.Contains("+5,0 Prozentpunkte") &&
      YearComparison.Describe(rate,Tool.Excel)!.Text.Contains("-2,0 Prozentpunkte"),"Anteile werden in Prozentpunkten verglichen");
    foreach(var keys in new[]{new[]{"2024 · USD","2025 · EUR"},new[]{"2025","2024"},new[]{"2023","2025"},new[]{"2024","2025 (Ziel)"}})
      check(YearComparison.Describe(rate with {Percent=false,Keys=keys},Tool.Excel)==null,
        "Keine Jahresdifferenz für "+string.Join(" und ",keys));
    foreach(var tool in new[]{ Tool.Chat,Tool.Notebook,Tool.Other,Tool.Canvas,Tool.Files,Tool.Code,Tool.Mail,Tool.Excel })
      check(!(plan.Input with { Sources=[new(tool,"Ein kleiner Test.")] }).AllowProvider,"Lokale Quelle bleibt lokal "+tool);
    using var cts=new CancellationTokenSource();
    cts.Cancel();
    try { ParallelPlan.Prepare(plan.Input,cts.Token); throw new Exception("Abbruch fehlt"); }
    catch(OperationCanceledException) { check(true,"Abbruch der Vorbereitung"); }
    long now=0;
    var flow=new Flow(new(),clock:()=>now,join:true);
    flow.Answer(PlanningChecks.Example.Text);
    flow.Observe(new(2,2,2,Tool.Slides),null);
    var preview=flow.Current!;
    var pinned=flow.Pin(preview,preview.Options[0])!;
    now=45001;
    check(flow.Pin(preview,preview.Options[0])==null && pinned.Sources.Single().Text==PlanningChecks.Example.Text,
      "Nach Ablauf nur vorher ausdrücklich festgehaltene Kopie verfügbar");
    flow.Clear();
    var sample=PlanningChecks.Example;
    flow.Observe(sample.Source,sample); now+=900;flow.Observe(sample.Source,sample);
    flow.Answer("Berlin und Leipzig im Projektbericht. Bitte Umsatz prüfen. Die Auslastung liegt bei 63 Prozent.");
    flow.Observe(new(5,5,5,Tool.Word),null);
    var linked=flow.Pin(flow.Current!,flow.Current!.Options[0])!;
    check(linked.Sources.Length==2 && !linked.AllowProvider &&
      ParallelPlan.Prepare(linked,default).Items.Any(x=>x.Body.Contains("63 Prozent") && x.Body.Contains("72 Prozent")),
      "Zwei Quellen bleiben im lokalen Arbeitsbereich erhalten");
    flow.Answer(PlanningChecks.Table);flow.Observe(new(6,6,6,Tool.Slides),null);
    var grid=ParallelPlan.Prepare(flow.Pin(flow.Current!,flow.Current!.Options[0])!,default);
    check(!grid.CanAsk && grid.Items.Any(x=>x.Kind==TaskKind.Reply && x.Body.Contains("34") && x.Body.Contains("12,5")),
      "Aus einer Tabelle entstehen lokal Kennzahlen und eine passende Mail");
    var table=grid.Items.Single(x=>x.Data!=null);
    string dir=export ? Path.GetFullPath("../work/parallel-fixture") : Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(dir);
    foreach(var item in new[]{deck,mail,table})
    {
      var bytes=ParallelDocuments.Build(item,plan.Input.Style,plan.Note);
      using var archive=new ZipArchive(new MemoryStream(bytes));
      var parts=archive.Entries.Select(e=>{using var f=e.Open();return XDocument.Load(f);}).ToArray();
      string text=string.Join("\n",parts.Select(p=>p.Root!.Value));
      check(text.Contains(plan.Note) && parts.All(p=>!p.Descendants().Attributes("TargetMode").Any()) &&
        (item==deck ? text.Contains("72 %") : item==table ? text.Contains("Quartal") && text.Contains("12,5") : text.Contains("Guten Tag")),
        "Passive Office-Datei mit eigenem Beitrag und Originalwerten "+item.Name);
      string file=Path.Combine(dir,item.Kind+item.Extension);
      if(export && File.Exists(file)) file=Path.Combine(dir,item.Kind+Guid.NewGuid().ToString("N")+item.Extension);
      ParallelDocuments.SaveNew(file,item,bytes);
      try { ParallelDocuments.SaveNew(file,item,[1]);throw new Exception("Überschrieben"); }
      catch(IOException){check(File.ReadAllBytes(file).SequenceEqual(bytes),"Existierende Datei bleibt unverändert");}
      if(!export)File.Delete(file);
    }
    if(!export)Directory.Delete(dir);
  }
}
