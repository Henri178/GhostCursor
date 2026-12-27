using System.Runtime.InteropServices;

namespace GhostCursor;

// A review is bound to the exact document, window, position and visible
// draft. The local host can request a preview, but has no commit message.
internal sealed record SlideAnchor(Destination After,int Length,int NextId)
{
  internal static SlideAnchor Capture(OfficeWindow window,int position)
  {
    if(window.App!="POWERPNT" || position is <0 or >9999)throw new InvalidOperationException();
    dynamic view=window.Bind();
    try
    {
      dynamic document=view.Presentation;
      if((int)document.ReadOnly!=0 || (int)view.ViewType is not (1 or 9))throw new InvalidOperationException();
      dynamic slides=document.Slides;
      int count=slides.Count;
      int index=position==0?(int)view.View.Slide.SlideIndex:position;
      if(index<1 || index>count)throw new InvalidOperationException("Folie fehlt");
      dynamic slide=slides[index];
      int id=slide.SlideID;
      int next=index==count?0:(int)slides[index+1].SlideID;
      return new(new(window,(string)document.FullName,id,index,(int)slide.Shapes.Count,true),count,next);
    }
    finally { Marshal.ReleaseComObject(view); }
  }
  internal bool Current() => this==Capture(After.Window,After.Index);
}

internal sealed record SlideReview(SlideAnchor Anchor,Draft Draft,Design Style,long Until)
{
  internal static Draft Prepare(ParallelPlan plan)
  {
    var item=plan.Current.Pages!=null?plan.Current:plan.Items.FirstOrDefault(x=>x.Pages!=null);
    if(item?.Pages is not {Length:>0 and <=6} pages)throw new InvalidOperationException("Keine Folien");
    // Make the preview independent of subsequent tab changes or late model answers.
    var copy=pages.Select(p=>p with { Points=[..p.Points] }).ToList();
    if(!string.IsNullOrWhiteSpace(plan.Note))
    {
      var lines=plan.Note.ReplaceLineEndings("\n").Split('\n',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries);
      if(lines.Length>5 || lines.Any(l=>l.Length>175))throw new InvalidOperationException("Beitrag zu lang");
      copy.Add(new(Tool.Notes,"Ergänzung",lines));
    }
    if(copy.Any(p=>string.IsNullOrWhiteSpace(p.Heading) || p.Points.Length is <1 or >5 ||
       p.Points.Any(string.IsNullOrWhiteSpace)))throw new InvalidOperationException("Inhalt prüfen");
    return new(TaskKind.Deck,item.Name,string.Join("\n\n",copy.Select(p=>p.Text)),Pages:copy.ToArray());
  }
}

// The dispatcher invalidates old button callbacks as soon as a new target
// is requested. The Office worker checks the same generation between writes.
internal sealed class SlidePlacement(Func<long>? clock=null)
{
  private readonly Func<long> time=clock??(()=>Environment.TickCount64);
  private long generation;
  private SlideReview? current;
  private int approval;
  internal long Reset()
  {
    current=null;
    Interlocked.Exchange(ref approval,0);
    return Interlocked.Increment(ref generation);
  }
  internal bool Active(long id)=>id==Interlocked.Read(ref generation);
  internal SlideReview? Show(long id,SlideAnchor anchor,Draft draft,Design style)
  {
    if(!Active(id) || current!=null)return null;
    return current=new(anchor,draft,style,time()+120000);
  }
  internal bool Claim(long id,SlideReview review)
  {
    return Active(id) && ReferenceEquals(current,review) && time()<review.Until &&
      Interlocked.CompareExchange(ref approval,1,0)==0;
  }
  internal void Insert(long id,SlideReview review,Func<bool> focused)
  {
    bool Valid()=>Active(id) && focused();
    if(!Valid() || !ReferenceEquals(review,current) || time()>=review.Until ||
       Interlocked.CompareExchange(ref approval,2,1)!=1)
      throw new InvalidOperationException("Freigabe fehlt");
    Storyboard.InsertAnchored(review,Valid);
  }
}
