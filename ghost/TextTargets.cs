using System.IO;
using System.Runtime.InteropServices;

namespace GhostCursor;

// Capture and commit run on the same Office STA. The UI only receives the
// preview. Each adapter accepts one reviewed operation at a fixed target.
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
  internal ExcelTable? Table=>(target as OfficeText)?.Table;
  internal bool Claim()=>Environment.TickCount64<until && Interlocked.CompareExchange(ref consumed,1,0)==0;
  internal void Commit(Func<bool> current)
  {
    bool Valid()=>Environment.TickCount64<until && current() && Environment.TickCount64<until;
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
  internal ExcelTable? Table { get; }
  private bool Word=>window.App=="WINWORD";
  public string Label { get; }
  public string Action=>Word?"Absatz ergänzen":Table is {} table?$"{table.Rows*table.Columns} Zellen füllen":"Zelle füllen";

  private OfficeText(OfficeWindow window,object owner,object range,string document,string address,string place,ExcelTable? table=null)
  {
    Table=table;
    this.window=window;
    this.owner=owner;
    this.range=range;
    this.document=document;
    this.address=address;
    if(!Word)sheetName=(string)((dynamic)owner).Name;
    Label=(Word?"Word":"Excel")+" · "+Path.GetFileName(document)+" · "+place;
  }

  internal static OfficeText Capture(OfficeWindow window,ExcelTable? table=null)
  {
    if(table!=null && window.App!="EXCEL")throw new InvalidOperationException();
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
        if((int)cell.Areas.Count!=1 || (int)cell.Rows.Count!=(table?.Rows??1) ||
           (int)cell.Columns.Count!=(table?.Columns??1))throw new InvalidOperationException();
        string address=cell.Address;
        target=new(window,(object)cell.Worksheet,(object)cell,(string)cell.Worksheet.Parent.FullName,
          address,(string)cell.Worksheet.Name+" · "+address.Replace("$",""),table);
      }
      else throw new InvalidOperationException();
      target.Check((object)view,false);
      return target;
    }
    finally { Marshal.ReleaseComObject(view); }
  }

  // Validation.Type on a single unconstrained Excel cell raises error 1004.
  // Even an input-only rule can mark a reserved cell. Reject every rule.
  private static bool HasValidation(object cell)
  {
    dynamic rule=((dynamic)cell).Validation;
    try { _=(int)rule.Type;return true; }
    catch(COMException error) when(error.ErrorCode==unchecked((int)0x800A03EC)) {return false;}
  }

  // A rectangular Range.Validation.Type can be ambiguous. Excel returns
  // error 1004 from SpecialCells when no cell in the range has a rule.
  // The earlier, detailed check still inspects every rule individually.
  private bool HasTableRule()
  {
    const int AllValidation=-4174;
    dynamic spot=range;
    object found;
    try { found=spot.SpecialCells(AllValidation); }
    catch(COMException error) when(error.ErrorCode==unchecked((int)0x800A03EC)) {return false;}
    return spot.Application.Intersect(spot,found)!=null;
  }

  // A comment can start in a previous paragraph and end in the next.
  // Word omits it from the intervening range's own Comments collection.
  // Inspect anchor positions only, without retrieving any comment text.
  private bool Annotated(Func<bool>? valid)
  {
    dynamic comments=((dynamic)owner).Comments;
    int count=comments.Count;
    if(count==0)return false;
    int start=((dynamic)range).Start;
    for(int i=1;i<=count;i++)
    {
      if(i%8==0 && valid!=null && !valid())throw new InvalidOperationException();
      dynamic scope=comments[i].Scope;
      if((int)scope.StoryType==1 && (int)scope.Start<=start && (int)scope.End>start)return true;
    }
    return (int)comments.Count!=count;
  }

  private void Check(object bound,bool writing,Func<bool>? valid=null)
  {
    dynamic view=bound, spot=range;
    if(Word)
    {
      dynamic doc=view.Document;
      if(!ReferenceEquals(owner,(object)doc) || (string)doc.FullName!=document ||
         (bool)doc.ReadOnly || (int)doc.ProtectionType!=-1 ||
         (int)doc.Windows.Count!=1 || (int)spot.StoryType!=1 || (int)spot.Tables.Count!=0 ||
         (int)spot.ContentControls.Count!=0 || spot.ParentContentControl!=null ||
         (int)spot.Comments.Count!=0 || Annotated(valid) ||
         (int)spot.Fields.Count!=0 || (int)spot.Revisions.Count!=0 || (int)spot.Font.Hidden!=0 ||
         (int)spot.Paragraphs[1].Range.Start!=(int)spot.Start)
        throw new InvalidOperationException("Absatz belegt oder aktiv");
      RequireVacant(bound,writing);
      return;
    }
    dynamic sheet=view.ActiveSheet;
    dynamic book=sheet.Parent;
    if(!ReferenceEquals(owner,(object)sheet) || (string)sheet.Name!=sheetName || (string)book.FullName!=document ||
       (bool)book.ReadOnly || (int)book.Windows.Count!=1 || (int)view.SelectedSheets.Count!=1 ||
       (bool)sheet.ProtectContents ||
       (string)spot.Address!=address || spot.EntireRow.Hidden is not false || spot.EntireColumn.Hidden is not false ||
       spot.MergeCells is not false || spot.HasArray is not false ||
       spot.ListObject!=null || (int)spot.Hyperlinks.Count!=0 ||
       Table==null && (string)spot.NumberFormat is not ("General" or "Standard" or "@"))
      throw new InvalidOperationException("Zelle belegt oder aktiv");
    if(Table is {} table)
    {
      // ListObjects may expand into a neighbouring blank range. Never edit
      // structured or refreshed sheets through the rectangular adapter.
      if((int)sheet.ListObjects.Count!=0 || (int)sheet.PivotTables().Count!=0 || (int)sheet.QueryTables.Count!=0 ||
         (int)spot.Areas.Count!=1 || (int)spot.Rows.Count!=table.Rows || (int)spot.Columns.Count!=table.Columns)
        throw new InvalidOperationException();
      dynamic numbers=spot.Cells[2,2].Resize[table.Rows-1,table.Columns-1];
      if(numbers.NumberFormatLocal is not string format ||
         !table.NumberFormat(format,(string)view.Application.DecimalSeparator))throw new InvalidOperationException();
      const int visible=12;
      if((int)spot.SpecialCells(visible).Count!=table.Rows*table.Columns ||
         spot.Rows[1].NumberFormat is not ("General" or "Standard" or "@") ||
         spot.Columns[1].NumberFormat is not ("General" or "Standard" or "@"))
        throw new InvalidOperationException();
      bool last=writing && valid==null;
      if(last && HasTableRule())throw new InvalidOperationException();
      if(!last || (int)sheet.Comments.Count!=0 || (int)sheet.CommentsThreaded.Count!=0)
      {
        dynamic cells=spot.Cells;
        for(int row=1;row<=table.Rows;row++)
        {
          if(valid!=null && !valid())throw new InvalidOperationException();
          for(int col=1;col<=table.Columns;col++)
          {
            dynamic cell=cells[row,col];
            if(cell.Comment!=null || cell.CommentThreaded!=null || !last && HasValidation((object)cell))
              throw new InvalidOperationException();
          }
        }
      }
    }
    RequireVacant(bound,writing);
  }

  private void RequireVacant(object bound,bool writing)
  {
    dynamic view=bound,spot=range;
    if(Word)
    {
      if((bool)view.Document.TrackRevisions || (int)spot.Bookmarks.Count!=0)
        throw new InvalidOperationException("Absatz geschützt");
      dynamic cursor=view.Selection.Range;
      if((int)cursor.StoryType!=1 ||
         (writing ? (int)cursor.Start<(int)spot.End && (int)cursor.End>=(int)spot.Start :
           (int)cursor.Start!=(int)spot.Start || (int)cursor.End!=(int)spot.Start) ||
         (int)spot.End!=(int)spot.Start+1 || (string)spot.Text!="\r")
        throw new InvalidOperationException("Absatz belegt oder aktiv");
    }
    else if(Table is {} table)
    {
      if(!ReferenceEquals(owner,(object)view.ActiveSheet) || (string)spot.Worksheet.Name!=sheetName ||
         (string)spot.Worksheet.Parent.FullName!=document || (bool)spot.Worksheet.ProtectContents ||
         (int)view.SelectedSheets.Count!=1 || (string)spot.Address!=address ||
         (writing ? view.Application.Intersect(view.Selection,spot)!=null : (string)view.Selection.Address!=address) ||
         spot.HasFormula is not false || !table.Empty((object?)spot.Value2))
        throw new InvalidOperationException("Zielbereich belegt oder aktiv");
    }
    else if(spot.Comment!=null || HasValidation(range) || (string)spot.Address!=address ||
            (writing ? view.Application.Intersect(view.Selection,spot)!=null : (string)view.Selection.Address!=address) ||
            spot.HasFormula is not false || spot.Value2!=null)
      throw new InvalidOperationException("Zelle belegt oder aktiv");
  }

  public void Insert(string body,Func<bool> valid)
  {
    if(!valid() || !Drafts.Allowed(body) || string.IsNullOrWhiteSpace(body))throw new InvalidOperationException();
    string text=body.ReplaceLineEndings(Word?"\r":"\n");
    if(Table!=null ? Table.Body!=body : !Word && "=+-@'".Contains(text.TrimStart()[0]))throw new InvalidOperationException();
    var cells=Table?.Cells();
    dynamic view=window.Bind(),spot=range;
    try
    {
      if(!valid())throw new InvalidOperationException();
      Check((object)view,true,valid);
      // The foreground and cancellation check can itself yield to Office.
      // Sample mutable protection, selection and contents again after it.
      if(!valid())throw new InvalidOperationException();
      if(Table==null)
      {
        Check((object)view,true,valid);
        if(!valid())throw new InvalidOperationException();
        RequireVacant((object)view,true);
      }
      else Check((object)view,true);
      if(Word)spot.InsertBefore(text);
      else if(Table is {} table)
      {
        // A single COM assignment, no cut/paste, autofill or repair writes.
        spot.Value2=cells;
        if(spot.HasFormula is not false || !table.Matches((object?)spot.Value2))
          throw new InvalidOperationException();
      }
      else
      {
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
