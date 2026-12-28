using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Xml.Linq;

namespace GhostCursor;

internal static partial class ParallelDocuments
{
  private static XElement PlotTree(SlidePage page,int index,int count,Design style)
  {
    var tree=Tree();
    int id=1;
    int paper=style.Look switch { Look.Studio=>0x2F1417,Look.Editorial=>0xF3F8FA,_=>0xFFFFFF };
    int[] palette=style.Palette;
    foreach(var part in PlotLayout.Draw(page,index,count,.068f,paper,palette[0],palette[1]))
    {
      static int Emu(double points)=>(int)Math.Round(points*12700);
      string color=$"{part.Color&255:X2}{(part.Color>>8)&255:X2}{(part.Color>>16)&255:X2}";
      var shape=new XElement(P+"sp",
        new XElement(P+"nvSpPr",new XElement(P+"cNvPr",new XAttribute("id",++id),new XAttribute("name","GC "+part.Name)),
          new XElement(P+"cNvSpPr",part.Text==null?null:new XAttribute("txBox","1")),new XElement(P+"nvPr")),
        new XElement(P+"spPr",new XElement(A+"xfrm",
          new XElement(A+"off",new XAttribute("x",Emu(part.X*960)),new XAttribute("y",Emu(part.Y*540))),
          new XElement(A+"ext",new XAttribute("cx",Emu(part.Width*960)),new XAttribute("cy",Emu(part.Height*540)))),
          new XElement(A+"prstGeom",new XAttribute("prst","rect"),new XElement(A+"avLst")),
          part.Text==null?Fill(color):new XElement(A+"noFill"),new XElement(A+"ln",new XElement(A+"noFill"))));
      if(part.Text is {} value)
      {
        string face=part.Bold?style.Font:"Aptos";
        int size=Fit(part,face,value);
        shape.Add(new XElement(P+"txBody",
          new XElement(A+"bodyPr",new XAttribute("anchor","ctr"),new XAttribute("wrap",part.Wrap?"square":"none"),
            new[]{"lIns","tIns","rIns","bIns"}.Select(n=>new XAttribute(n,0)),new XElement(A+"normAutofit")),
          new XElement(A+"lstStyle"),new XElement(A+"p",
            new XElement(A+"pPr",new XAttribute("algn",part.Right?"r":"l"),new XElement(A+"buNone")),
            new XElement(A+"r",new XElement(A+"rPr",new XAttribute("lang","de-DE"),
              new XAttribute("sz",size*100),new XAttribute("b",part.Bold?1:0),Fill(color),
              new XElement(A+"latin",new XAttribute("typeface",face))),new XElement(A+"t",value)))));
      }
      tree.Add(shape);
    }
    return tree;
  }

  // A standalone export has no PowerPoint window to measure. Use local
  // glyph advances with a small allowance for the Office font renderer.
  private static int Fit(PlotPart part,string face,string text)
  {
    var font=new Typeface(new FontFamily(face),FontStyles.Normal,part.Bold?FontWeights.Bold:FontWeights.Normal,FontStretches.Normal);
    for(int size=(int)Math.Round(part.Size*540);size>14;size--)
    {
      var line=new FormattedText(text,CultureInfo.GetCultureInfo("de-DE"),FlowDirection.LeftToRight,
        font,size,Brushes.Black,1);
      if(line.Width<=part.Width*960*.965 && line.Height<=part.Height*540*.97)return size;
    }
    return 14;
  }
}
