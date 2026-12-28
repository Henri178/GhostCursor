using System.IO;
using System.IO.Compression;
using System.Xml.Linq;

namespace GhostCursor;

internal static partial class ParallelDocuments
{
  private static readonly XNamespace C=Base+"drawingml/2006/chart", X=Base+"spreadsheetml/2006/main";

  // AddChart2 opens Excel in the foreground. Build an editable native chart
  // with an embedded workbook and matching caches before touching PowerPoint.
  internal static byte[] ChartSlide(Selection data,Idea kind,Design style,string marker)
  {
    if(data.Series is <1 or >5 || data.Count is <1 or >40 ||
       kind is not (Idea.Line or Idea.Column or Idea.Bar) ||
       data.Values.Cast<double>().Any(v=>!double.IsFinite(v)))throw new InvalidDataException();
    using var buffer=new MemoryStream();
    using(var zip=new ZipArchive(buffer,ZipArchiveMode.Create,true))
    {
      var pack=new Package(zip);
      pack.Workbook(ChartWorkbook(data));
      pack.Part("ppt/charts/chart1.xml",ChartXml(data,kind,style),"drawingml.chart");
      pack.Links("ppt/charts/_rels/chart1.xml.rels",("package","../embeddings/data.xlsx"));
      var frame=new XElement(P+"graphicFrame",
        new XElement(P+"nvGraphicFramePr",new XElement(P+"cNvPr",new XAttribute("id",2),new XAttribute("name",marker)),
          new XElement(P+"cNvGraphicFramePr"),new XElement(P+"nvPr")),
        new XElement(P+"xfrm",new XElement(A+"off",new XAttribute("x",975360),new XAttribute("y",891540)),
          new XElement(A+"ext",new XAttribute("cx",10241280),new XAttribute("cy",5074920))),
        new XElement(A+"graphic",new XElement(A+"graphicData",new XAttribute("uri",C.NamespaceName),
          new XElement(C+"chart",new XAttribute(R+"id","rId2")))));
      Presentation(pack,style,[],frame);
      pack.Finish();
    }
    return buffer.ToArray();
  }

  private static XElement TreeWithChart(XElement frame)
  {
    var tree=Tree();
    tree.Add(frame);
    return tree;
  }

  private static byte[] ChartWorkbook(Selection data)
  {
    using var buffer=new MemoryStream();
    using(var zip=new ZipArchive(buffer,ZipArchiveMode.Create,true))
    {
      var pack=new Package(zip);
      pack.Links("_rels/.rels",("officeDocument","xl/workbook.xml"));
      pack.Links("xl/_rels/workbook.xml.rels",("worksheet","worksheets/sheet1.xml"),("styles","styles.xml"));
      XElement Xf(int format)=>new(X+"xf",new XAttribute("numFmtId",format),new XAttribute("fontId",0),
        new XAttribute("fillId",0),new XAttribute("borderId",0),new XAttribute("applyNumberFormat",1));
      pack.Part("xl/styles.xml",new XElement(X+"styleSheet",
        new XElement(X+"fonts",new XElement(X+"font")),
        new XElement(X+"fills",new XElement(X+"fill",new XElement(X+"patternFill",new XAttribute("patternType","none")))),
        new XElement(X+"borders",new XElement(X+"border")),
        new XElement(X+"cellStyleXfs",Xf(0)),new XElement(X+"cellXfs",Xf(0),Xf(10)),
        new XElement(X+"cellStyles",new XElement(X+"cellStyle",new XAttribute("name","Normal"),
          new XAttribute("xfId",0),new XAttribute("builtinId",0)))),"spreadsheetml.styles");
      pack.Part("xl/workbook.xml",new XElement(X+"workbook",new XElement(X+"sheets",new XElement(X+"sheet",
        new XAttribute("name","Daten"),new XAttribute("sheetId",1),new XAttribute(R+"id","rId1")))),"spreadsheetml.sheet.main");
      var sheet=new XElement(X+"sheetData");
      for(int row=0;row<=data.Count;row++)
      {
        var line=new XElement(X+"row",new XAttribute("r",row+1));
        for(int col=0;col<=data.Series;col++)
        {
          var cell=new XElement(X+"c",new XAttribute("r",$"{(char)('A'+col)}{row+1}"));
          if(row==0 || col==0)
          {
            string label=row>0?data.Labels[row-1]:col==0?data.Category:data.Keys[col-1];
            // Labels are literal strings, including those beginning with '='.
            cell.Add(new XAttribute("t","inlineStr"),new XElement(X+"is",
              new XElement(X+"t",new XAttribute(XNamespace.Xml+"space","preserve"),label)));
          }
          else cell.Add(new XAttribute("s",data.Percent?1:0),new XElement(X+"v",data.Values[row-1,col-1]));
          line.Add(cell);
        }
        sheet.Add(line);
      }
      pack.Part("xl/worksheets/sheet1.xml",new XElement(X+"worksheet",sheet),"spreadsheetml.worksheet");
      pack.Finish();
    }
    return buffer.ToArray();
  }

  private static XElement ChartXml(Selection data,Idea kind,Design style)
  {
    bool line=kind==Idea.Line,bar=kind==Idea.Bar;
    string format=data.Percent?"0.##%":"General";
    bool direct=line && data.Series==1 && data.Count<=8 &&
      data.Values.Cast<double>().All(v=>data.Format(v).Length<=8 &&
        (!data.Percent || decimal.Round((decimal)v*100,2)==(decimal)v*100));
    XElement Val(string key,object value)=>new(C+key,new XAttribute("val",value));
    XElement Reference(string type,string range,object[] values)=>new(C+(type+"Ref"),
      new XElement(C+"f","Daten!"+range),new XElement(C+(type+"Cache"),
        type=="num"?new XElement(C+"formatCode",format):null,Val("ptCount",values.Length),
        values.Select((v,i)=>new XElement(C+"pt",new XAttribute("idx",i),new XElement(C+"v",v)))));
    XElement Series(int j)
    {
      char column=(char)('B'+j);
      int rgb=style.Palette[j];
      var fill=style.Look==Look.Native
        ?new XElement(A+"solidFill",new XElement(A+"schemeClr",new XAttribute("val","accent"+(j+1))))
        :Fill($"{rgb&255:X2}{rgb>>8&255:X2}{rgb>>16&255:X2}");
      return new(C+"ser",Val("idx",j),Val("order",j),
        new XElement(C+"tx",Reference("str",$"${column}$1",[data.Keys[j]])),
        new XElement(C+"spPr",line?new XElement(A+"ln",new XAttribute("w",28575),fill):fill),
        line?new XElement(C+"marker",Val("symbol","circle"),Val("size",7),
          new XElement(C+"spPr",fill,new XElement(A+"ln",new XElement(A+"noFill")))):null,
        new XElement(C+"cat",Reference("str",$"$A$2:$A${data.Count+1}",data.Labels)),
        new XElement(C+"val",Reference("num",$"${column}$2:${column}${data.Count+1}",
          Enumerable.Range(0,data.Count).Select(i=>(object)data.Values[i,j]).ToArray())),
        line?Val("smooth",0):null);
    }
    XElement AxisLine()=>new(C+"spPr",new XElement(A+"ln",new XElement(A+"noFill")));
    XElement Labels()=>new(C+"txPr",new XElement(A+"bodyPr"),new XElement(A+"lstStyle"),new XElement(A+"p",
      new XElement(A+"pPr",new XElement(A+"defRPr",new XAttribute("sz",1200),Fill("435364")))));
    var plot=new XElement(C+"plotArea",new XElement(C+"layout"),
      new XElement(C+(line?"lineChart":"barChart"),line?null:Val("barDir",bar?"bar":"col"),
        Val("grouping",line?"standard":"clustered"),Val("varyColors",0),
        Enumerable.Range(0,data.Series).Select(Series),
        direct?new XElement(C+"dLbls",Labels(),Val("dLblPos","t"),Val("showLegendKey",0),
          Val("showVal",1),Val("showCatName",0),Val("showSerName",0)):null,
        line?Val("smooth",0):null,Val("axId",1),Val("axId",2)),
      new XElement(C+"catAx",Val("axId",1),new XElement(C+"scaling",Val("orientation","minMax")),
        Val("delete",0),Val("axPos",bar?"l":"b"),Val("majorTickMark","none"),Val("minorTickMark","none"),
        Val("tickLblPos","low"),AxisLine(),Labels(),Val("crossAx",2)),
      new XElement(C+"valAx",Val("axId",2),new XElement(C+"scaling",Val("orientation","minMax")),
        Val("delete",0),Val("axPos",bar?"b":"l"),new XElement(C+"majorGridlines",
          new XElement(C+"spPr",new XElement(A+"ln",new XAttribute("w",8000),Fill("DFE7EB")))),
        new XElement(C+"numFmt",new XAttribute("formatCode",format),new XAttribute("sourceLinked",0)),
        Val("majorTickMark","none"),Val("minorTickMark","none"),Val("tickLblPos","low"),
        AxisLine(),Labels(),Val("crossAx",1),Val("crossBetween","between")));
    var title=new XElement(C+"title",new XElement(C+"tx",new XElement(C+"rich",new XElement(A+"bodyPr"),
      new XElement(A+"lstStyle"),new XElement(A+"p",new XElement(A+"r",
        new XElement(A+"rPr",new XAttribute("b",1),new XAttribute("sz",2400),Fill(style.Accent[1..]),new XElement(A+"latin",new XAttribute("typeface",style.Font))),
        new XElement(A+"t",data.Title))))),Val("overlay",0));
    return new(C+"chartSpace",new XAttribute(XNamespace.Xmlns+"c",C),new XAttribute(XNamespace.Xmlns+"a",A),
      new XElement(C+"chart",title,plot,data.Series>1?new XElement(C+"legend",Val("legendPos","b"),Val("overlay",0),Labels()):null,
        Val("plotVisOnly",1)),new XElement(C+"externalData",new XAttribute(R+"id","rId1"),Val("autoUpdate",0)));
  }
}
