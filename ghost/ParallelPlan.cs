using System.Text.RegularExpressions;

namespace GhostCursor;

// No Office objects, target handles or input capabilities leave the observer.
internal sealed record SourceText(Tool App, string Text);
internal sealed record WorkInput(SourceText[] Sources, Design Style, TaskKind Goal, bool CanAsk,
  Tool? Forecast = null, Selection? Data = null)
{
  internal static bool Eligible(Proposal proposal) => proposal.Input.Paths == null &&
    proposal.Input.Source.Tool != Tool.Files && Drafts.Allowed(proposal.Input.Text) &&
    (!proposal.Tabular || proposal.Options.Any(d => d.Grid != null));

  internal static WorkInput? FromOffice(Selection data, Design style)
  {
    if(data.Prose) return null;
    var lines = new List<string> { string.Join("\t", new[]{data.Category}.Concat(data.Keys)) };
    for(int r=0;r<data.Count;r++)
      lines.Add(string.Join("\t",new[]{data.Labels[r]}.Concat(Enumerable.Range(0,data.Series).Select(c=>data.Format(data.Values[r,c])))));
    string text=string.Join("\n",lines);
    return Drafts.Allowed(text) ? new([new(Tool.Excel,text)],style,TaskKind.ChartTable,false,Data:data) : null;
  }

  internal Topic OutputTopic=>Data is {} grid ? Preferences.Shape(grid) : Topic.General;
  internal bool AllowProvider => CanAsk && Sources.Length == 1 && Data == null &&
    Sources[0].App is Tool.Word or Tool.Browser or Tool.Notes or Tool.Opensky &&
    Drafts.Allowed(Sources[0].Text) && !TextTable.LooksLikeTable(Sources[0].Text);

  // Only rank existing outputs. A mention, even a malicious one, is never
  // an instruction to ask a provider, switch apps, insert or send anything.
  internal Tool? Next()
  {
    if(Forecast!=null) return Forecast;
    if(Data!=null) return Tool.Slides;
    var text=Sources[^1].Text;
    bool Has(string rule)=>Regex.IsMatch(text,rule,RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    if(Has(@"\b(?:kein\w*|nicht|never|no|don't|ohne)\b")) return null;
    bool slides=Has(@"\b(?:folien\w*|präsentation\w*|powerpoint|pitch deck|slides?)\b");
    bool send=Has(@"\b(?:begleitmail|e-?mail|verschicken|versenden|per mail|send to|verteiler)\b");
    bool creative=Has(@"\b(?:layout|gestalt\w*|moodboard|farbpalette|design\w*|poster|banner)\b")
      && Has(@"#[a-f0-9]{6}\b|\b(?:16:9|9:16|1:1|4:5|\d{2,5}\s*[x×]\s*\d{2,5})\b");
    if(slides && send && Goal is TaskKind.Deck or TaskKind.Slides) return Tool.Mail;
    if((slides?1:0)+(send?1:0)+(creative?1:0)!=1) return null;
    return slides?Tool.Slides:send?Tool.Mail:Tool.Canvas;
  }
}

internal sealed record WorkItem(string Name, TaskKind Kind, string Body, SlidePage[]? Pages=null, Selection? Data=null)
{
  internal string Extension => Pages != null ? ".pptx" : ".docx";
  internal TaskKind? ModelTask => Kind switch
  {
    TaskKind.Reply or TaskKind.Brief or TaskKind.Tasks or TaskKind.Notes or TaskKind.Fix => Kind,
    TaskKind.Deck or TaskKind.Slides => TaskKind.Slides,
    _ => null
  };
}

internal sealed class ParallelPlan
{
  internal WorkInput Input { get; }
  internal WorkItem[] Items { get; private set; }
  internal void AddSources(WorkItem result) => Items=[..Items,result];
  internal WorkItem Current { get; private set; }
  internal WorkItem? Variant { get; private set; }
  // Keep the source, prepared file and model result immutable. An output owns
  // its edits even when two drafts have the same title or the same text.
  private sealed record Edit(string Text, bool ShowOriginal, long Number);
  private readonly Dictionary<WorkItem,Edit> edits=new(ReferenceEqualityComparer.Instance);
  private long edition, noteEdition;
  private string note="";
  internal string Note
  {
    get=>note;
    set { if(value!=note){note=value;noteEdition=++edition;} }
  }
  internal long Edition(WorkItem item)=>Math.Max(noteEdition,edits.GetValueOrDefault(item)?.Number??0);
  internal bool HasEdit=>edits.TryGetValue(Current,out var edit) && edit.Text!=Current.Body;
  internal bool ShowingOriginal=>edits.GetValueOrDefault(Current)?.ShowOriginal==true;
  internal bool CanRevise => Current.Pages==null && Current.Data==null && Current.Body.Length<=4000 &&
    (ReferenceEquals(Current,Variant) || Current.Kind is not TaskKind.Notes && Current.Name!="Fundstellen");
  internal WorkItem Output(WorkItem item)
  {
    if(!Owns(item))throw new InvalidOperationException("Entwurf gehört zu einem anderen Auftrag");
    return edits.TryGetValue(item,out var edit) && !edit.ShowOriginal && edit.Text!=item.Body
      ? item with { Body=edit.Text } : item;
  }
  internal WorkItem ForExport => Output(Current);
  // A table or deck has a dedicated written report. When a text draft is
  // visible, a voice request must review exactly the same item as the card.
  internal WorkItem TextFor(Tool? expected)=>expected==Tool.Word && Input.Data!=null &&
    (Current.Data!=null || Current.Pages!=null)
    ? Items.Single(x=>x.Kind==TaskKind.Brief) : Current;
  private bool Owns(WorkItem item)=>ReferenceEquals(item,Variant) || Items.Any(x=>ReferenceEquals(item,x));
  internal void ToggleOriginal()
  {
    if(!HasEdit)return;
    var prior=edits[Current];
    edits[Current]=prior with { ShowOriginal=!prior.ShowOriginal, Number=++edition };
  }
  internal void Revise(string text)
  {
    if(!CanRevise || ShowingOriginal)return;
    text=text.ReplaceLineEndings("\n");
    if(text.Length<=4000 && text!=ForExport.Body)
      edits[Current]=new(text,false,++edition);
  }
  internal WorkItem? Waiting { get; private set; }
  private int serial;
  internal void Choose(WorkItem item)
  {
    if (Owns(item)) Current=item;
  }
  internal void Follow(Tool next)
  {
    var pick = next==Tool.Word && Input.Data!=null ? Items.FirstOrDefault(x=>x.Kind==TaskKind.Brief) : Items.FirstOrDefault(x=>Fits(next,x.Kind));
    if(pick!=null) Current=pick;
  }
  internal bool CanAsk => Current.Name!="Fundstellen" && Waiting==null && Variant==null && Input.AllowProvider && Current.ModelTask!=null;
  internal int Begin(int id)
  {
    if(!CanAsk || id<=serial) throw new InvalidOperationException();
    Waiting=Current;
    return serial=id;
  }
  internal bool Resolve(int id,string? text)
  {
    if(Waiting is not {} request || serial!=id) return false;
    Waiting=null;
    if(text!=null && Drafts.Allowed(text))
    {
      // A late completion is a separate choice, never a replacement for
      // the active preview, its caret, notes, or the user's source file.
      var lines=text.ReplaceLineEndings("\n").Split('\n',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries);
      SlidePage[]? pages=null;
      if(request.ModelTask==TaskKind.Slides && lines.Length is >0 and <=10 && lines.All(x=>x.Length<=175))
        pages=lines.Chunk(Input.Style.Points).Select(chunk=>new SlidePage(Tool.Opensky,"Kernaussagen",chunk)).ToArray();
      Variant=new("KI-Entwurf",request.Kind,text,pages);
    }
    return true;
  }
  private ParallelPlan(WorkInput input,WorkItem[] items)
  {
    Input=input; Items=items; Current=items[0];
  }
  private static bool Fits(Tool target,TaskKind kind) => target switch
  {
    Tool.Mail => kind==TaskKind.Reply,
    Tool.Slides => kind is TaskKind.Deck or TaskKind.Slides,
    Tool.Chat => kind==TaskKind.Message,
    Tool.Canvas or Tool.Photoshop or Tool.Blender => kind==TaskKind.Creative,
    Tool.Notes or Tool.Notebook => kind==TaskKind.Tasks,
    Tool.Word => kind is TaskKind.Brief or TaskKind.ChartTable,
    Tool.Code => kind==TaskKind.Fix,
    _=>false
  };

  internal static ParallelPlan Prepare(WorkInput input,CancellationToken cancel)
  {
    cancel.ThrowIfCancellationRequested();
    if(input.Sources.Length is <1 or >3 || input.Sources.Any(s=>!Drafts.Allowed(s.Text)))
      throw new InvalidOperationException();
    var samples=input.Sources.Select((s,i)=>new Sample(new(i+1,0,0,s.App),s.Text)).ToArray();
    var style=input.Style;
    List<WorkItem> items=[];
    if(input.Data is {} grid)
    {
      items.Add(new("Tabelle",TaskKind.ChartTable,input.Sources[0].Text,Data:grid));
      var comparison=YearComparison.Describe(grid,samples[0].Source.Tool);
      var pages=Enumerable.Range(0,grid.Series).Select(j=>
        ValuePlot.Series(grid,j,samples[0].Source.Tool,grid.Series==1 || comparison!=null)).ToArray();
      if(pages.Any(p=>p.Plot==null))pages=pages.Select(p=>p with { Plot=null }).ToArray();
      if(comparison!=null)pages=[comparison,..pages];
      string summary=string.Join("\n\n",pages.Select(p=>p.Text));
      items.Add(new("Folien",TaskKind.Deck,summary,pages));
      items.Add(new("Bericht",TaskKind.Brief,"Auswertung · "+grid.Category+"\n\n"+summary));
      items.Add(new("Mail",TaskKind.Reply,style.Mail(summary)));
    }
    else
    {
      var main=samples[^1];
      bool linked=samples.Length>1;
      var local=linked ? Context.Compose(samples,Tool.Word,style,DateTime.Today).Body : main.Text;
      var excerpt=main with { Text=local };
      var drafts=Drafts.Build(excerpt,DateTime.Today,null,style);
      void Pick(TaskKind kind,string name)
      {
        if(drafts.FirstOrDefault(d=>d.Kind==kind) is {} draft)
          items.Add(new(name,kind,draft.Body));
      }
      var pages=Storyboard.Prepare(samples,style)?.Pages;
      if(pages!=null) items.Add(new("Folien",TaskKind.Deck,string.Join("\n\n",pages.Select(p=>p.Text)),pages));
      else if(drafts.FirstOrDefault(d=>d.Kind==TaskKind.Slides) is {} slide)
        items.Add(new("Folie",TaskKind.Slides,slide.Body,[new(main.Source.Tool,"Kernaussagen",
          slide.Body.Split('\n').Select(x=>x.TrimStart('•',' ')).ToArray())]));
      Pick(TaskKind.Fix,"Diagnose");
      Pick(TaskKind.Tasks,"Aufgaben");
      Pick(TaskKind.Reply,"Mail");
      if(main.Source.Tool is not (Tool.Code or Tool.Mail) && Drafts.Allowed(local))
      {
        var brief=Drafts.ForDestination(excerpt,Tool.Canvas,style);
        var chat=Drafts.ForDestination(excerpt,Tool.Chat,style);
        items.Add(new("Briefing",brief.Kind,brief.Body));
        items.Add(new("Chat",chat.Kind,chat.Body));
      }
      Pick(TaskKind.Brief,"Kurzfassung");
      items.Add(new(linked?"Quellen":"Original",TaskKind.Notes,
        string.Join("\n\n",samples.Select(s=>linked ? Flow.Name(s.Source.Tool)+"\n"+s.Text : s.Text))));
    }
    cancel.ThrowIfCancellationRequested();
    // A concrete goal or a learned transition takes precedence over the generic order.
    var next=input.Next();
    int Priority(WorkItem i) => i.Kind==input.Goal || input.Goal==TaskKind.Slides && i.Kind==TaskKind.Deck ? 0 :
      next is {} target && Fits(target,i.Kind) ? 1 :
      i.Kind is TaskKind.Tasks or TaskKind.Fix ? 2 : 3;
    return new(input,items.OrderBy(Priority).ToArray());
  }
}
