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

internal enum SheetView { Blocked, Target, Other }
internal enum OfficeWriteMode { Direct, OtherSheet, OtherWindow }

internal readonly record struct ExcelBounds(int Row,int Column,int Rows,int Columns)
{
  internal static ExcelBounds Read(object source)
  {
    dynamic area=source;
    return new((int)area.Row,(int)area.Column,(int)area.Rows.Count,(int)area.Columns.Count);
  }

  // Strict comparison leaves at least one full row or column between the
  // rectangles. Never ask Excel for cells beyond the edge of a worksheet.
  internal bool SeparatedFrom(ExcelBounds other)=>
    Row+Rows<other.Row || other.Row+other.Rows<Row ||
    Column+Columns<other.Column || other.Column+other.Columns<Column;
}

// Unlike the full window check, these two reads cannot call back into Office.
internal sealed record OfficeWriteState(SlidePlacement Slot,long Id,ForegroundWatch? Watch)
{
  internal bool Active=>Slot.Active(Id) && Watch?.Steady!=false;
}

internal sealed class TextReview(ITextTarget target,string body,long until)
{
  private int consumed;
  internal string Label { get; }=target.Label;
  internal string Action { get; }=target.Action;
  internal bool MoveAway=>target is OfficeText;
  internal OfficeWindow? Destination=>(target as OfficeText)?.Window;
  internal SheetView InspectSheet()=>Remaining>0 && target is OfficeText office ?
    office.InspectSheet() : SheetView.Blocked;
  internal long Remaining=>Math.Max(0,until-Environment.TickCount64);
  internal string Body=>body;
  internal bool Pending=>Volatile.Read(ref consumed)==0;
  internal ExcelTable? Table=>(target as OfficeText)?.Table;
  internal bool Claim()=>Environment.TickCount64<until && Interlocked.CompareExchange(ref consumed,1,0)==0;
  internal void Commit(Func<bool> current,OfficeWriteState? state=null)=>Apply(current,OfficeWriteMode.Direct,state);
  private void Apply(Func<bool> current,OfficeWriteMode mode,OfficeWriteState? state)
  {
    bool Valid()=>Environment.TickCount64<until && current() && Environment.TickCount64<until;
    if(Interlocked.CompareExchange(ref consumed,2,1)!=1 || !Valid() || !Drafts.Allowed(body))
      throw new InvalidOperationException();
    if(target is OfficeText office)office.InsertReviewed(body,Valid,mode,until,state);
    else target.Insert(body,Valid);
  }
  internal bool CommitBeside(ForegroundPartner front,Func<bool> active)=>CommitBeside(front,active,null);
  internal bool CommitBeside(ForegroundPartner front,Func<bool> active,OfficeWriteState? state)
  {
    bool sheet=front.SameExcelWindow(Destination);
    bool Current()=>active() && (sheet?front.CurrentExcelWindow(Destination):front.Current(Destination));
    Apply(Current,sheet?OfficeWriteMode.OtherSheet:OfficeWriteMode.OtherWindow,state);
    return Current();
  }
}

internal sealed class OfficeText : ITextTarget
{
  private readonly OfficeWindow window;
  private readonly object owner,range;
  private readonly string document,address;
  private readonly string? sheetName;
  internal OfficeWindow Window=>window;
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

  internal static OfficeText Capture(OfficeWindow window,ExcelTable? table=null,Func<bool>? current=null)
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
      target.Check((object)view,false,current);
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

  // Excel can extend a ListObject into a neighbouring blank cell. Keep a
  // one-cell margin, including corners. Inspect only the list source type
  // and bounds on the reviewed sheet, never data in the surrounding cells.
  private void CheckListSpace(Func<bool>? valid)
  {
    const int LocalRange=1; // xlSrcRange
    dynamic sheet=owner;
    if((int)sheet.PivotTables().Count!=0 || (int)sheet.QueryTables.Count!=0)
      throw new InvalidOperationException();
    dynamic lists=sheet.ListObjects;
    int count=lists.Count;
    if(count==0)return;
    var target=ExcelBounds.Read(range);
    for(int i=1;i<=count;i++)
    {
      if(i%8==0 && valid!=null && !valid())throw new InvalidOperationException();
      dynamic list=lists[i];
      if((int)list.SourceType!=LocalRange || !target.SeparatedFrom(ExcelBounds.Read((object)list.Range)))
        throw new InvalidOperationException();
    }
    if((int)lists.Count!=count)throw new InvalidOperationException();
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

  // Always validate the original worksheet, even when the working sheet
  // has a cell at the identical address. Read no working-sheet data.
  private void CheckSheet(object bound,object? working)
  {
    dynamic view=bound,sheet=owner,book=sheet.Parent;
    if(!ReferenceEquals(owner,(object)((dynamic)range).Worksheet) ||
       !ReferenceEquals(working??owner,(object)view.ActiveSheet) ||
       (string)sheet.Name!=sheetName || (string)book.FullName!=document ||
       (bool)book.ReadOnly || (int)book.Windows.Count!=1 || (int)view.SelectedSheets.Count!=1 ||
       (int)sheet.Visible!=-1 || (bool)sheet.ProtectContents)
      throw new InvalidOperationException("Blatt oder Arbeitsmappe geändert");
    if(working!=null && (ReferenceEquals(working,owner) ||
       !ReferenceEquals((object)book,(object)((dynamic)working).Parent) ||
       !ReferenceEquals(working,(object)view.Selection.Worksheet)))
      throw new InvalidOperationException("Anderes Arbeitsblatt wählen");
  }

  // Metadata only. Enabling a button never grants permission to insert.
  internal SheetView InspectSheet()
  {
    if(Word || OfficeWindow.GetForegroundWindow()!=window.Handle)return SheetView.Blocked;
    try
    {
      dynamic view=window.Bind();
      try
      {
        object active=view.ActiveSheet;
        bool same=ReferenceEquals(active,owner);
        CheckSheet((object)view,same?null:active);
        return same?SheetView.Target:SheetView.Other;
      }
      finally { Marshal.ReleaseComObject(view); }
    }
    catch(Exception) { return SheetView.Blocked; }
  }

  private void Check(object bound,bool writing,Func<bool>? valid=null,object? working=null,bool final=false)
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
    CheckSheet(bound,working);
    dynamic sheet=owner;
    if((string)spot.Address!=address || spot.EntireRow.Hidden is not false || spot.EntireColumn.Hidden is not false ||
       spot.MergeCells is not false || spot.HasArray is not false ||
       spot.ListObject!=null || (int)spot.Hyperlinks.Count!=0 ||
       Table==null && (string)spot.NumberFormat is not ("General" or "Standard" or "@"))
      throw new InvalidOperationException("Zelle belegt oder aktiv");
    if(Table is {} table)
    {
      if((int)spot.Areas.Count!=1 || (int)spot.Rows.Count!=table.Rows || (int)spot.Columns.Count!=table.Columns)
        throw new InvalidOperationException();
      dynamic numbers=spot.Cells[2,2].Resize[table.Rows-1,table.Columns-1];
      if(numbers.NumberFormatLocal is not string format ||
         !table.NumberFormat(format,(string)view.Application.DecimalSeparator))throw new InvalidOperationException();
      const int visible=12;
      if((int)spot.SpecialCells(visible).Count!=table.Rows*table.Columns ||
         spot.Rows[1].NumberFormat is not ("General" or "Standard" or "@") ||
         spot.Columns[1].NumberFormat is not ("General" or "Standard" or "@"))
        throw new InvalidOperationException();
      if(final && HasTableRule())throw new InvalidOperationException();
      if(!final || (int)sheet.Comments.Count!=0 || (int)sheet.CommentsThreaded.Count!=0)
      {
        dynamic cells=spot.Cells;
        for(int row=1;row<=table.Rows;row++)
        {
          if(valid!=null && !valid())throw new InvalidOperationException();
          for(int col=1;col<=table.Columns;col++)
          {
            dynamic cell=cells[row,col];
            if(cell.Comment!=null || cell.CommentThreaded!=null || !final && HasValidation((object)cell))
              throw new InvalidOperationException();
          }
        }
      }
    }
    // Re-read the geometry even if the list count did not change.
    CheckListSpace(valid);
    RequireVacant(bound,writing,working);
  }

  private void RequireVacant(object bound,bool writing,object? working=null)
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
      return;
    }
    CheckSheet(bound,working);
    if((string)spot.Address!=address || spot.HasFormula is not false ||
       working==null && (writing ? view.Application.Intersect(view.Selection,spot)!=null : (string)view.Selection.Address!=address) ||
       (Table is {} table ? !table.Empty((object?)spot.Value2) :
         spot.Comment!=null || spot.CommentThreaded!=null || HasValidation(range) || spot.Value2!=null))
      throw new InvalidOperationException("Zielbereich belegt oder aktiv");
  }

  public void Insert(string body,Func<bool> valid)=>Write(body,valid,OfficeWriteMode.Direct,null);
  internal void InsertReviewed(string body,Func<bool> current,OfficeWriteMode mode,long until,OfficeWriteState? state)
  {
    if(mode==OfficeWriteMode.OtherSheet && window.App!="EXCEL")throw new InvalidOperationException();
    Write(body,current,mode,current,until,state);
  }
  private void Write(string body,Func<bool> valid,OfficeWriteMode mode,Func<bool>? live,
    long until=0,OfficeWriteState? state=null)
  {
    if(!valid() || !Drafts.Allowed(body) || string.IsNullOrWhiteSpace(body))throw new InvalidOperationException();
    string text=body.ReplaceLineEndings(Word?"\r":"\n");
    if(Table!=null ? Table.Body!=body : !Word && "=+-@'".Contains(text.TrimStart()[0]))throw new InvalidOperationException();
    var cells=Table?.Cells();
    dynamic view=window.Bind(),spot=range;
    try
    {
      // A background workbook may show another worksheet. Pin that view for
      // this approval, but always use the reviewed worksheet and range.
      // The explicit same-window sheet action still requires a different sheet.
      object? working=null;
      if(!Word && mode!=OfficeWriteMode.Direct)
      {
        object active=view.ActiveSheet;
        if(mode==OfficeWriteMode.OtherSheet || !ReferenceEquals(active,owner))working=active;
      }
      if(!valid())throw new InvalidOperationException();
      Check((object)view,true,valid,working);
      // The foreground and cancellation check can itself yield to Office.
      // Sample mutable protection, selection and contents again after it.
      if(!valid())throw new InvalidOperationException();
      if(Table==null)
      {
        Check((object)view,true,valid,working);
        if(!valid())throw new InvalidOperationException();
        if(live==null)Check((object)view,true,null,working,final:true);
        else RequireVacant((object)view,true,working);
      }
      else Check((object)view,true,live,working,final:true);
      if(live!=null)
      {
        // The last window check can yield to edits that leave the text
        // empty, e.g. a comment, a hidden row or a validation rule.
        // Repeat the target checks and finish with the content read.
        var front=OfficeWindow.GetForegroundWindow();
        bool Steady()=>OfficeWindow.GetForegroundWindow()==front && state?.Active!=false &&
          Environment.TickCount64<until;
        if(front==0 || !live())throw new InvalidOperationException();
        Check((object)view,true,Steady,working,final:true);
        if(!Steady())throw new InvalidOperationException();
      }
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
      if(working!=null)CheckSheet((object)view,working);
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
