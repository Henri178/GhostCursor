namespace GhostCursor;

// Same geometry for the generated PPTX and the live PowerPoint window.
// Widths are fractions of slide width, font sizes fractions of slide height.
// Shape names are stable, independent of worksheet labels.
internal sealed record PlotPart(string Name,float X,float Y,float Width,float Height,int Color,
  string? Text=null,float Size=0,bool Bold=false,bool Right=false,bool Wrap=false);

internal static class PlotLayout
{
  internal static int Accent(int background,int preferred)
  {
    // Stay as close to the theme hue as possible, including on dark
    // slide masters. Do not rely on hue alone to convey the sign.
    int target=Storyboard.Ink(background,preferred);
    if(target==preferred)return preferred;
    for(int i=1;i<20;i++)
    {
      int Channel(int shift)=>((((preferred>>shift)&255)*(20-i)+((target>>shift)&255)*i)/20)<<shift;
      int candidate=Channel(0)|Channel(8)|Channel(16);
      if(Storyboard.Ink(background,candidate)==candidate)return candidate;
    }
    return target;
  }

  internal static IEnumerable<PlotPart> Draw(SlidePage page,int index,int count,float inset,int paper,int primary,int secondary)
  {
    var plot=page.Plot??throw new InvalidOperationException();
    int ink=Storyboard.Ink(paper,0x302117),muted=Accent(paper,0x756451);
    int up=Accent(paper,primary),down=Accent(paper,secondary);
    float right=1-inset,full=right-inset;
    yield return new("Akzent",inset,.095f,.057f,.009f,up);
    yield return new("Seite",inset+.075f,.068f,.28f,.06f,muted,$"{index:00}   /   {count:00}",.031f,true);
    yield return new("Titel",inset,.148f,full,.11f,ink,page.Heading,.071f,true);
    yield return new("Kategorie",.44f,.068f,right-.44f,.06f,muted,plot.Category,.031f,true,true);

    float start=.285f,stop=.69f,step=(stop-start)/plot.Rows.Length;
    float x=inset+full*.254f,width=full*.436f,axis=x+plot.Origin*width;
    float height=Math.Min(.043f,step*.42f);
    yield return new("Nulllinie",axis-.0008f,start,.0016f,stop-start,muted);
    for(int i=0;i<plot.Rows.Length;i++)
    {
      var row=plot.Rows[i];
      float y=start+step*(i+.5f),length=width*row.Distance;
      int color=length<0?down:length>0?up:muted;
      yield return new("Zeile "+(i+1),inset,y-step/2,full*.232f,step,ink,row.Label,.039f);
      if(length!=0)
        yield return new("Balken "+(i+1),axis+Math.Min(0,length),y-height/2,Math.Abs(length),height,color);
      yield return new("Wert "+(i+1),inset+full*.711f,y-step/2,full*.289f,step,ink,row.Value,.043f,true,true);
    }
    yield return new("Abschluss",inset,.733f,full,.002f,muted);
    int highlights=plot.Findings.Length;
    for(int i=0;i<highlights;i++)
    {
      float w=highlights>1?full*.487f:full;
      float left=i==0?inset:right-w;
      var finding=plot.Findings[i];
      yield return new("Hinweis "+(i+1),left,.75f,w,.053f,muted,finding.Caption,.029f,false,i>0);
      yield return new("Befund "+(i+1),left,.801f,w,.07f,ink,finding.Detail,.037f,true,i>0);
    }
    yield return new("Grundlage",inset,highlights==0?.79f:.892f,full,.061f,muted,page.Points[^1],.028f);
  }
}
