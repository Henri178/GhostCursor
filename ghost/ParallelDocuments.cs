using System.IO;
using System.IO.Compression;
using System.Xml.Linq;

namespace GhostCursor;

// Generate passive, self-contained Office parts in RAM. Text is always an
// XML text node. No input drivers, Office automation, URLs, macros or templates.
internal static partial class ParallelDocuments
{
  private const string Base="http://schemas.openxmlformats.org/";
  private static readonly XNamespace W=Base+"wordprocessingml/2006/main", A=Base+"drawingml/2006/main",
    P=Base+"presentationml/2006/main",R=Base+"officeDocument/2006/relationships",
    Rel=Base+"package/2006/relationships",Types=Base+"package/2006/content-types";

  private sealed class Package(ZipArchive zip)
  {
    private readonly XElement types=new(Types+"Types",
      new XElement(Types+"Default",new XAttribute("Extension","rels"),new XAttribute("ContentType","application/vnd.openxmlformats-package.relationships+xml")),
      new XElement(Types+"Default",new XAttribute("Extension","xml"),new XAttribute("ContentType","application/xml")));
    internal void Part(string path,XElement xml,string? type=null)
    {
      if(type!=null) types.Add(new XElement(Types+"Override",new XAttribute("PartName","/"+path),
        new XAttribute("ContentType","application/vnd.openxmlformats-officedocument."+type+"+xml")));
      using var file=zip.CreateEntry(path,CompressionLevel.Fastest).Open();
      xml.Save(file,SaveOptions.DisableFormatting);
    }
    internal void Links(string path,params (string Kind,string Path)[] items) =>
      Part(path,new XElement(Rel+"Relationships",items.Select((pair,i)=>new XElement(Rel+"Relationship",
        new XAttribute("Id","rId"+(i+1)),new XAttribute("Type",R.NamespaceName+"/"+pair.Kind),new XAttribute("Target",pair.Path)))));
    internal void Workbook(byte[] bytes)
    {
      types.Add(new XElement(Types+"Default",new XAttribute("Extension","xlsx"),
        new XAttribute("ContentType","application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")));
      using var file=zip.CreateEntry("ppt/embeddings/data.xlsx").Open();
      file.Write(bytes);
    }
    internal void Finish() => Part("[Content_Types].xml",types);
  }

  internal static byte[] Build(WorkItem item,Design style,string note)
  {
    using var buffer=new MemoryStream();
    using(var zip=new ZipArchive(buffer,ZipArchiveMode.Create,true))
    {
      var pack=new Package(zip);
      if(item.Pages is {} pages) Slides(pack,pages,style,note);
      else Word(pack,item,style,note);
      pack.Finish();
    }
    return buffer.ToArray();
  }
  internal static void SaveNew(string path,WorkItem item,byte[] prepared)
  {
    if(!Path.GetExtension(path).Equals(item.Extension,StringComparison.OrdinalIgnoreCase) ||
       Path.GetFileName(path).Contains(':')) throw new InvalidDataException();
    using var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None);
    output.Write(prepared);
  }

  private static void Word(Package pack,WorkItem item,Design style,string note)
  {
    string color=style.Accent[1..];
    XElement Para(string text,int size=23,string ink="192233",bool bold=false) =>
      new(W+"p",new XElement(W+"pPr",new XElement(W+"spacing",new XAttribute(W+"after",120))),
        new XElement(W+"r",new XElement(W+"rPr",
          new XElement(W+"rFonts",new XAttribute(W+"ascii",style.Font),new XAttribute(W+"hAnsi",style.Font)),
          bold ? new XElement(W+"b") : null,new XElement(W+"color",new XAttribute(W+"val",ink)),
          new XElement(W+"sz",new XAttribute(W+"val",size))),
          new XElement(W+"t",new XAttribute(XNamespace.Xml+"space","preserve"),text)));
    var body=new XElement(W+"body",Para(item.Name,42,color,true));
    if(item.Data is {} grid)
    {
      var table=new XElement(W+"tbl",new XElement(W+"tblPr",new XElement(W+"tblW",new XAttribute(W+"w",5000),new XAttribute(W+"type","pct"))),
        new XElement(W+"tblGrid",Enumerable.Range(0,grid.Series+1).Select(_=>new XElement(W+"gridCol",new XAttribute(W+"w",9000/(grid.Series+1))))));
      for(int i=0;i<=grid.Count;i++)
      {
        var row=new XElement(W+"tr");
        for(int j=0;j<=grid.Series;j++)
        {
          string text=i==0 ? j==0 ? grid.Category : grid.Keys[j-1] : j==0 ? grid.Labels[i-1] : grid.Format(grid.Values[i-1,j-1]);
          row.Add(new XElement(W+"tc",new XElement(W+"tcPr",new XElement(W+"shd",
            new XAttribute(W+"val","clear"),new XAttribute(W+"fill",i==0?color:i%2==0?"EEF2F8":"FFFFFF"))),
            Para(text,21,i==0?"FFFFFF":"17223B",i==0)));
        }
        table.Add(row);
      }
      body.Add(table,Para(""));
    }
    else foreach(string line in item.Body.ReplaceLineEndings("\n").Split('\n')) body.Add(Para(line));
    if(!string.IsNullOrWhiteSpace(note))
    {
      body.Add(Para("Ergänzung",28,color,true));
      foreach(string line in note.ReplaceLineEndings("\n").Split('\n')) body.Add(Para(line));
    }
    pack.Links("_rels/.rels",("officeDocument","word/document.xml"));
    pack.Part("word/document.xml",new XElement(W+"document",new XAttribute(XNamespace.Xmlns+"w",W),body),
      "wordprocessingml.document.main");
  }

  private static XElement Tree() => new(P+"spTree",
    new XElement(P+"nvGrpSpPr",new XElement(P+"cNvPr",new XAttribute("id",1),new XAttribute("name","")),
      new XElement(P+"cNvGrpSpPr"),new XElement(P+"nvPr")),new XElement(P+"grpSpPr"));
  private static XElement Fill(string hex) => new(A+"solidFill",new XElement(A+"srgbClr",new XAttribute("val",hex)));
  private static XElement Box(int id,int x,int y,int width,int height,string[] lines,string face,string color,int size,bool bold=false)
  {
    static int Emu(int pt)=>pt*12700;
    return new(P+"sp",
      new XElement(P+"nvSpPr",new XElement(P+"cNvPr",new XAttribute("id",id),new XAttribute("name","Text "+id)),
        new XElement(P+"cNvSpPr",new XAttribute("txBox","1")),new XElement(P+"nvPr")),
      new XElement(P+"spPr",new XElement(A+"xfrm",
        new XElement(A+"off",new XAttribute("x",Emu(x)),new XAttribute("y",Emu(y))),
        new XElement(A+"ext",new XAttribute("cx",Emu(width)),new XAttribute("cy",Emu(height)))),
        new XElement(A+"prstGeom",new XAttribute("prst","rect"),new XElement(A+"avLst")),new XElement(A+"noFill")),
      new XElement(P+"txBody",new XElement(A+"bodyPr",new XAttribute("anchor","ctr"),new XElement(A+"normAutofit")),
        new XElement(A+"lstStyle"),lines.Select(t=>new XElement(A+"p",
          new XElement(A+"pPr",new XElement(A+"spcAft",new XElement(A+"spcPts",new XAttribute("val",650)))),
          new XElement(A+"r",new XElement(A+"rPr",new XAttribute("lang","de-DE"),
            new XAttribute("sz",size*100),new XAttribute("b",bold?1:0),Fill(color),new XElement(A+"latin",new XAttribute("typeface",face))),
            new XElement(A+"t",t))))));
  }
  private static XElement Theme(Design style)
  {
    string[] names=["dk1","lt1","dk2","lt2","accent1","accent2","accent3","accent4","accent5","accent6","hlink","folHlink"];
    string[] colors=["131C33","FFFFFF","283752","EEF2F8",style.Accent[1..],"D27633","377D6B","687B98","8D668A","5B6DAA","2459A9","64437A"];
    XElement Font(string key)=>new(A+key,new XElement(A+"latin",new XAttribute("typeface",style.Font)),
      new XElement(A+"ea",new XAttribute("typeface","")),new XElement(A+"cs",new XAttribute("typeface","")));
    XElement Three(string key,Func<int,XElement> make)=>new(A+key,Enumerable.Range(1,3).Select(make));
    return new(A+"theme",new XAttribute("name",style.Name),new XElement(A+"themeElements",
      new XElement(A+"clrScheme",new XAttribute("name",style.Name),names.Select((n,i)=>new XElement(A+n,new XElement(A+"srgbClr",new XAttribute("val",colors[i]))))),
      new XElement(A+"fontScheme",new XAttribute("name",style.Name),Font("majorFont"),Font("minorFont")),
      new XElement(A+"fmtScheme",new XAttribute("name",style.Name),
        Three("fillStyleLst",_=>Fill(colors[4])),Three("lnStyleLst",i=>new XElement(A+"ln",new XAttribute("w",i*12700),Fill(colors[4]))),
        Three("effectStyleLst",_=>new XElement(A+"effectStyle",new XElement(A+"effectLst"))),
        Three("bgFillStyleLst",_=>Fill("FFFFFF")))));
  }
  private static void Slides(Package pack,SlidePage[] pages,Design style,string note)
  {
    if(!string.IsNullOrWhiteSpace(note))
      pages=[..pages,..note.ReplaceLineEndings("\n").Split('\n',StringSplitOptions.RemoveEmptyEntries)
        .Chunk(5).Select(lines=>new SlidePage(Tool.Notes,"Ergänzung",lines))];
    Presentation(pack,style,pages,null);
  }
  private static void Presentation(Package pack,Design style,SlidePage[] pages,XElement? chart)
  {
    const string prefix="presentationml.";
    pack.Links("_rels/.rels",("officeDocument","ppt/presentation.xml"));
    var links=new List<(string,string)>{("slideMaster","slideMasters/slideMaster1.xml")};
    var ids=new XElement(P+"sldIdLst");
    var master=new XElement(P+"sldMaster",new XElement(P+"cSld",Tree()),
      new XElement(P+"clrMap",new XAttribute("bg1","lt1"),new XAttribute("tx1","dk1"),new XAttribute("bg2","lt2"),new XAttribute("tx2","dk2"),
        new[]{"accent1","accent2","accent3","accent4","accent5","accent6","hlink","folHlink"}.Select(k=>new XAttribute(k,k))),
      new XElement(P+"sldLayoutIdLst",new XElement(P+"sldLayoutId",new XAttribute("id",2147483649),new XAttribute(R+"id","rId1"))));
    pack.Part("ppt/slideMasters/slideMaster1.xml",master,prefix+"slideMaster");
    pack.Links("ppt/slideMasters/_rels/slideMaster1.xml.rels",("slideLayout","../slideLayouts/slideLayout1.xml"),("theme","../theme/theme1.xml"));
    pack.Part("ppt/theme/theme1.xml",Theme(style),"theme");
    pack.Part("ppt/slideLayouts/slideLayout1.xml",new XElement(P+"sldLayout",new XAttribute("type","blank"),
      new XAttribute("preserve",1),new XElement(P+"cSld",new XAttribute("name","Leer"),Tree())),prefix+"slideLayout");
    pack.Links("ppt/slideLayouts/_rels/slideLayout1.xml.rels",("slideMaster","../slideMasters/slideMaster1.xml"));
    XElement TextTree(int i)
    {
      var page=pages[i];
      if(page.Plot!=null)return PlotTree(page,i+1,pages.Length,style);
      var tree=Tree();
      string color=style.Accent[1..];
      bool dark=style.Look==Look.Studio;
      string ink=dark?"FBFAFF":"162139",accent=dark?"B8B0FF":color;
      tree.Add(Box(2,56,28,840,46,[$"{i+1:00}   /   {pages.Length:00}"],"Aptos",accent,14,true));
      tree.Add(Box(3,56,80,843,141,[page.Heading],style.Font,ink,page.Heading.Length>88?25:page.Heading.Length>46?31:40,true));
      bool metric=page.Metric!=null;
      if(metric) tree.Add(Box(4,56,237,345,218,[page.Metric!],style.Font,accent,page.Metric!.Length>6?59:76,true));
      int units=page.Points.Sum(x=>1+x.Length/76);
      tree.Add(Box(5,metric?415:56,230,metric?470:843,265,page.Points,style.Font,
        metric?ink:accent,metric?22:units>9?13:units>6?16:units>3?20:25));
      return tree;
    }
    for(int i=0;i<(chart==null?pages.Length:1);i++)
    {
      var tree=chart==null?TextTree(i):TreeWithChart(chart);
      string bg=chart!=null?"FFFFFF":style.Look==Look.Studio?"17142F":style.Look==Look.Editorial?"FAF8F3":"FFFFFF";
      var slide=new XElement(P+"sld",new XAttribute(XNamespace.Xmlns+"p",P),new XAttribute(XNamespace.Xmlns+"a",A),
        new XElement(P+"cSld",new XElement(P+"bg",new XElement(P+"bgPr",Fill(bg))),tree));
      string path=$"slide{i+1}.xml";
      links.Add(("slide","slides/"+path));
      ids.Add(new XElement(P+"sldId",new XAttribute("id",256+i),new XAttribute(R+"id","rId"+links.Count)));
      pack.Part("ppt/slides/"+path,slide,prefix+"slide");
      string rels="ppt/slides/_rels/"+path+".rels";
      if(chart!=null)pack.Links(rels,("slideLayout","../slideLayouts/slideLayout1.xml"),("chart","../charts/chart1.xml"));
      else pack.Links(rels,("slideLayout","../slideLayouts/slideLayout1.xml"));
    }
    pack.Links("ppt/_rels/presentation.xml.rels",links.ToArray());
    pack.Part("ppt/presentation.xml",new XElement(P+"presentation",new XAttribute(XNamespace.Xmlns+"r",R),
      new XElement(P+"sldMasterIdLst",new XElement(P+"sldMasterId",new XAttribute("id",2147483648),new XAttribute(R+"id","rId1"))),
      ids,new XElement(P+"sldSz",new XAttribute("cx",12192000),new XAttribute("cy",6858000)),
      new XElement(P+"notesSz",new XAttribute("cx",6858000),new XAttribute("cy",9144000))),prefix+"presentation.main");
  }
}
