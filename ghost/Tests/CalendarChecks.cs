using GhostCursor;
using System.Dynamic;

internal static class CalendarChecks
{
  // Exercise late changes from a COM-like inspector without opening an account.
  internal static void Run(Action<bool,string> check)
  {
    var failed=new List<string>();
    void Test(bool ok,string label)
    {
      if(ok)check(true,label);
      else failed.Add(label);
    }
    var now=new DateTime(2026,1,7,9,0,0);
    Slot? Read(string text)=>Slot.Parse(text,now);
    var range=Read("Bitte morgen von 9 bis 11 Uhr für den Projekttermin vormerken.");
    Test(range?.Start==now.Date.AddDays(1).AddHours(9) && range.Minutes==120,
      "Enduhrzeit wird nicht zum Beginn");
    Test(Read("Am 09.01.2026 um 10.15 Uhr für 45 Minuten") is { Start.Hour:10,Start.Minute:15,Minutes:45 },
      "Punktnotation mit Uhr");
    Test(Read("Termin 2026-01-09 09:15–10:00") is { Start.Hour:9,Start.Minute:15,Minutes:45 },
      "Zeitfenster mit Minuten und Gedankenstrich");
    Test(Read("Treffen morgen von 9 Uhr bis 10:30 Uhr, 90 Minuten") is { Minutes:90 },
      "Endzeit und passende Dauer");
    Test(Read("Projekttermin um 11 Uhr am 09.01.2026") is { Start.Hour:11,Start.Day:9 },
      "Datum hinter der Uhrzeit");
    Test(Read("Treffen um 10:45 am 09.01.2026") is { Start.Hour:10,Start.Minute:45,Start.Day:9 },
      "Deutsches Datum nach der Uhrzeit");
    Test(Read("Treffen morgen um 9 Uhr für eine Stunde") is { Start.Hour:9,Minutes:60 },
      "Ausgeschriebene Stunde erhält die richtige Dauer");
    Test(Read("Am 09.01.2026 um 15 Uhr für anderthalb Stunden") is { Start.Hour:15,Minutes:90 },
      "Anderthalb Stunden in einer Notiz");
    Test(Read("Morgen von 9 bis 11 Uhr für zwei Stunden") is { Minutes:120 },
      "Passende Dauer in Worten");
    Test(Read("Morgen um 9 Uhr eine halbe Stunde") is { Minutes:30 },
      "Eine halbe Stunde in einer Notiz");
    Test(Read("Morgen 09:00-11:00 Uhr") is { Start.Hour:9,Minutes:120 },
      "Zeitfenster mit Uhr und Bindestrich ohne Leerzeichen");
    Test(Read("Bitte morgen um 9 Uhr für zwanzig Minuten blocken.") is { Minutes:20 },
      "Ausgeschriebene Minuten");
    Test(Read("Morgen um 9 Uhr für 45min") is { Minutes:45 },
      "Kurze Dauer direkt an der Zahl");
    foreach(var phrase in new[]{
      "von 11 bis 9 Uhr","von 10 bis 10 Uhr","09:15 bis 10:00 Uhr für 15 Minuten",
      "um 9 oder 11 Uhr","um 10 Uhr oder 11","10:00 AM","um 1:15 pm","um 11 Uhr (UTC+2)",
      "um 11 Uhr für 30 oder 45 Minuten","um 11 Uhr für 1,5 Stunden",
      "um 11 Uhr für 20 Min. und 45 Minuten","um 9 - 18 Uhr","um 10:30:15",
      "um 10 Uhr für 0 Minuten","um 10:00 Uhr, abgesagt","um 09:00 bis 10:00 oder 11 Uhr",
      "um 9:15 Uhr für 1 Std. 30 Min.","um 9 bis 11 Uhr für 3 Stunden",
      "um 9 Uhr für 1 Stunde und 30 Minuten","um 11 Uhr für 0,5h",
      "um 11 Uhr für 2h","um 11 Uhr für -30 Minuten","von 9 bis 11 Uhr CET",
      "von 9 bis 11 Uhr für eine Stunde","um 9 Uhr für mehrere Stunden","um 9 Uhr für einige Minuten",
      "um 9 Uhr für neun Stunden","um 9 Uhr für eine Stunde und 45 Minuten","um 9 Uhr für 3 bis 5 Minuten",
      "um 9 Uhr für ca. 20 bis 40 min","um 12:45-06:00","um 13:15+02:00 Uhr",
      "um 9 / 11 Uhr","um 9 Uhr / 11","um 10 Uhr (PM)","um 10 Uhr für 30 Minuten bis 1 Stunde"
    })
      Test(Read("Projekttermin morgen "+phrase)==null,"Unklare oder ungültige Zeit gesperrt · "+phrase);
    var mail=new Draft(TaskKind.Reply,"Antwort","Freigegebener Text für Nord");
    var time=new Slot(DateTime.Today.AddDays(2).AddHours(10),45);
    var appointment=new Draft(TaskKind.Calendar,"Termin",time.Description,time);
    dynamic app=new ExpandoObject();
    int displayed=0;
    dynamic Create()
    {
      dynamic item=new ExpandoObject();
      item.Recipients=new List<string>();
      item.Attachments=new List<string>();
      item.Body=""; item.Subject=""; item.BodyFormat=1;
      item.Display=(Action<bool>)(_=>displayed++);
      return item;
    }
    void Attempt(object item,Draft draft,Func<bool> valid)
    {
      app.CreateItem=(Func<int,object>)(_=>item);
      try { Outlook.PreviewItem((object)app,draft,valid); }
      catch(InvalidOperationException) {}
    }
    dynamic addressed=Create();
    addressed.Recipients.Add("fixture");
    Attempt((object)addressed,mail,()=>true);
    Test(displayed==0 && addressed.Body=="","Vorhandener Empfänger verhindert schon die Textübergabe");
    dynamic meeting=Create();
    meeting.Recipients.Add("fixture");
    Attempt((object)meeting,appointment,()=>true);
    Test(displayed==0 && meeting.Subject=="","Keine Termindaten bei vorausgefüllten Teilnehmern");
    dynamic taken=Create();
    taken.Body="Eigener Entwurf";
    Attempt((object)taken,mail,()=>true);
    Test(displayed==0 && taken.Body=="Eigener Entwurf","Vorausgefüllter Mailtext bleibt erhalten");
    displayed=0;
    dynamic stopped=Create();
    int calls=0;
    Attempt((object)stopped,mail,()=>++calls==1);
    Test(displayed==0 && stopped.Body=="","Abbruch während der Erstellung schützt den Inhalt");
    dynamic late=Create();
    var recipients=new RecipientCount();
    late.Recipients=recipients;
    Attempt((object)late,mail,()=>!recipients.Seen);
    Test(displayed==0 && recipients.Seen && late.Body=="","Abbruch während der Empfängerprüfung");
    dynamic file=Create();
    file.Attachments.Add("Beispiel");
    Attempt((object)file,mail,()=>true);
    Test(displayed==0 && file.Body=="","Entwurf mit unerwartetem Anhang bleibt unberührt");
    displayed=0;
    dynamic changed=Create();
    changed.BodyFormat=2;
    ((System.ComponentModel.INotifyPropertyChanged)changed).PropertyChanged+=(_,e)=>
    {
      if(e.PropertyName=="BodyFormat")changed.Recipients.Add("fixture");
    };
    Attempt((object)changed,mail,()=>true);
    Test(displayed==0 && changed.Body=="","Ein beim Formatwechsel hinzugefügter Empfänger sperrt die Ausgabe");
    dynamic rewritten=Create();
    ((System.ComponentModel.INotifyPropertyChanged)rewritten).PropertyChanged+=(_,e)=>
    {
      if(e.PropertyName=="Body" && rewritten.Body==mail.Body)rewritten.Body="Anderer Entwurf";
    };
    Attempt((object)rewritten,mail,()=>true);
    Test(displayed==0 && rewritten.Body=="Anderer Entwurf","Geänderter Mailtext verhindert die Anzeige");
    if(failed.Count>0)throw new Exception(string.Join(Environment.NewLine,failed));
  }
}

public sealed class RecipientCount
{
  public bool Seen {get;private set;}
  public int Count { get { Seen=true;return 0; } }
}
