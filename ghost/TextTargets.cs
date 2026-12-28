using System.IO;
using System.Runtime.InteropServices;

namespace GhostCursor;

// Capture and commit run on the same Office STA. The UI only receives the
// description. Each adapter accepts one plain-text operation at a fixed target.
internal interface ITextTarget
{
  string Label { get; }
  string Action { get; }
  void Insert(string body,Func<bool> valid);
}

internal sealed class TextReview(ITextTarget target,string body,long until)
{
  private int consumed;
  internal string Label { get; }=target.Label;
  internal string Action { get; }=target.Action;
  internal bool MoveAway=>target is OfficeText;
  internal string? OtherApp=>target is OfficeText office ? office.App : null;
  internal long Remaining=>Math.Max(0,until-Environment.TickCount64);
  internal string Body=>body;
  internal bool Claim()=>Environment.TickCount64<until && Interlocked.CompareExchange(ref consumed,1,0)==0;
  internal void Commit(Func<bool> current)
  {
    bool Valid()=>Environment.TickCount64<until && current();
    if(Interlocked.CompareExchange(ref consumed,2,1)!=1 || !Valid() || !Drafts.Allowed(body))
      throw new InvalidOperationException();
    target.Insert(body,Valid);
  }
  internal bool CommitBeside(ForegroundPartner front,Func<bool> active)
  {
    bool Current()=>active() && front.Current(OtherApp);
    Commit(Current);
    return Current();
  }
}

internal sealed class OfficeText : ITextTarget
{
  private readonly OfficeWindow window;
  private readonly object owner,range;
  private readonly string document,address;
  private readonly string? sheetName;
  internal string App=>window.App;
  private bool Word=>window.App=="WINWORD";
  public string Label { get; }
  public string Action=>Word?"Absatz ergänzen":"Zelle füllen";

  private OfficeText(OfficeWindow window,object owner,object range,string document,string address,string place)
  {
    this.window=window;
    this.owner=owner;
    this.range=range;
    this.document=document;
    this.address=address;
    if(!Word)sheetName=(string)((dynamic)owner).Name;
    Label=(Word?"Word":"Excel")+" · "+Path.GetFileName(document)+" · "+place;
  }

  internal static OfficeText Capture(OfficeWindow window)
  {
    dynamic view=window.Bind();
    try
    {
      OfficeText target;
      if(window.App=="WINWORD")
      {
        dynamic cursor=view.Selection.Range;
        if((int)cursor.Start!=(int)cursor.End || (int)cursor.StoryType!=1)throw new InvalidOperationException();
        dynamic paragraph=cursor.Paragraphs[1].Range.Duplicate;
        target=new(window,(object)view.Document,(object)paragraph,(string)view.Document.FullName,"",
          "Leerer Absatz bei Zeichen "+(int)paragraph.Start);
      }
      else if(window.App=="EXCEL")
      {
        dynamic cell=view.Selection;
        if((double)cell.CountLarge!=1)throw new InvalidOperationException();
        string address=cell.Address;
        target=new(window,(object)cell.Worksheet,(object)cell,(string)cell.Worksheet.Parent.FullName,
          address,(string)cell.Worksheet.Name+" · "+address.Replace("$",""));
      }
      else throw new InvalidOperationException();
      target.Check((object)view,false);
      return target;
    }
    finally { Marshal.ReleaseComObject(view); }
  }

  private void Check(object bound,bool writing)
  {
    dynamic view=bound, spot=range;
    if(Word)
    {
      dynamic doc=view.Document;
      dynamic cursor=view.Selection.Range;
      if(!ReferenceEquals(owner,(object)doc) || (string)doc.FullName!=document ||
         (bool)doc.ReadOnly || (int)doc.ProtectionType!=-1 || (bool)doc.TrackRevisions ||
         (int)doc.Windows.Count!=1 || (int)spot.StoryType!=1 || (int)spot.Tables.Count!=0 ||
         (int)spot.ContentControls.Count!=0 || spot.ParentContentControl!=null ||
         (int)spot.Fields.Count!=0 || (int)spot.Revisions.Count!=0 || (int)spot.Font.Hidden!=0 ||
         (int)spot.End!=(int)spot.Start+1 || (string)spot.Text!="\r" ||
         (int)spot.Paragraphs[1].Range.Start!=(int)spot.Start ||
         writing && ((int)cursor.StoryType!=1 ||
           (int)cursor.Start<(int)spot.End && (int)cursor.End>=(int)spot.Start))
        throw new InvalidOperationException("Absatz belegt oder aktiv");
      return;
    }
    dynamic sheet=view.ActiveSheet;
    dynamic book=sheet.Parent;
    if(!ReferenceEquals(owner,(object)sheet) || (string)sheet.Name!=sheetName || (string)book.FullName!=document ||
       (bool)book.ReadOnly || (int)book.Windows.Count!=1 || (int)view.SelectedSheets.Count!=1 ||
       (bool)sheet.ProtectContents ||
       (string)spot.Address!=address || (bool)spot.EntireRow.Hidden || (bool)spot.EntireColumn.Hidden ||
       spot.MergeCells is not false || spot.HasArray is not false || spot.HasFormula is not false ||
       spot.ListObject!=null || spot.Comment!=null || (int)spot.Hyperlinks.Count!=0 ||
       (string)spot.NumberFormat is not ("General" or "Standard" or "@") ||
       writing && view.Application.Intersect(view.Selection,spot)!=null || spot.Value2!=null)
      throw new InvalidOperationException("Zelle belegt oder aktiv");
  }

  public void Insert(string body,Func<bool> valid)
  {
    if(!valid() || !Drafts.Allowed(body) || string.IsNullOrWhiteSpace(body))throw new InvalidOperationException();
    dynamic view=window.Bind(),spot=range;
    try
    {
      Check((object)view,true);
      if(Word)
      {
        string text=body.ReplaceLineEndings("\r");
        if(!valid() || (string)spot.Text!="\r" || !valid())throw new InvalidOperationException();
        spot.InsertBefore(text);
      }
      else
      {
        string text=body.ReplaceLineEndings("\n");
        if("=+-@'".Contains(text.TrimStart()[0]) || !valid() || spot.HasFormula is not false ||
           spot.Value2!=null || !valid())throw new InvalidOperationException();
        spot.Value2="'"+text;
        if(spot.HasFormula is not false || (string)spot.Value2!=text)throw new InvalidOperationException();
      }
    }
    finally { Marshal.ReleaseComObject(view); }
  }
}

internal sealed record BrowserText(FieldTarget Field) : ITextTarget
{
  public string Label=>"Browser · Leeres Textfeld";
  public string Action=>"Feld füllen";
  public void Insert(string body,Func<bool> valid)=>Field.Fill(body,0,valid);
}

internal sealed record MailDraft(Surface Window) : ITextTarget
{
  public string Label=>"Outlook · Neue Mail ohne Empfänger";
  public string Action=>"Entwurf öffnen";
  public void Insert(string body,Func<bool> valid)=>Outlook.Preview(Window,new(TaskKind.Reply,"Mail",body),valid);
}
