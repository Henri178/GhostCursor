using GhostCursor;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

// Real Office documents, deterministic session clock. Never activate a window,
// use global input, or insert anything into Word. Only export the checked text.
internal static class FieldSource
{
  [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint hwnd, out int pid);

  private static void Check(bool ok, string description)
  {
    if (!ok) throw new InvalidOperationException(description);
    Console.WriteLine("OK " + description);
  }

  internal static int Run(string directory)
  {
    string folder = Path.GetFullPath(directory);
    if (Directory.Exists(folder) || File.Exists(folder) || folder.StartsWith(@"\\") ||
        Process.GetProcessesByName("WINWORD").Length != 0)
      throw new InvalidOperationException("Neuer lokaler Testordner und freie Word-Instanz erforderlich");
    Directory.CreateDirectory(folder);
    string workbook = Path.Combine(folder, "Testpark.xlsx");
    string output = Path.Combine(folder, "GhostCursor - Bericht.txt");
    var previous = Process.GetProcessesByName("EXCEL").Select(p => p.Id).ToHashSet();
    dynamic excel = Activator.CreateInstance(Type.GetTypeFromProgID("Excel.Application", true)!)!;
    GetWindowThreadProcessId((nint)(int)excel.Hwnd, out int pid);
    Check(pid > 0 && !previous.Contains(pid) && (int)excel.Workbooks.Count == 0, "Eigene Excel-Instanz");
    dynamic? book = null, word = null, doc = null;
    try
    {
      book = excel.Workbooks.Add();
      dynamic sheet = book.Worksheets[1];
      sheet.Name = "Messreihe";
      sheet.Range["A1:C4"].Value2 = new object[,] {
        { "Testpark", "2024 · MWh", "2025 · MWh" },
        { "Nord", 30, 44 }, { "Süd", 52, 48 }, { "West", 17, 20 }
      };
      sheet.Range["A:E"].ColumnWidth = 19;
      sheet.Range["E2"].Value2 = "Eigene Notiz";
      book.SaveAs(workbook, 51);
      excel.Visible = true;
      sheet.Range["A1:C4"].Select();
      var source = OfficeWindow.Inspect((nint)(int)excel.Hwnd) ?? throw new Exception("Excel-Fenster fehlt");
      Check(source.Pid == pid && source.App == "EXCEL" && (string)book.FullName == workbook,
        "Auswahl im eigenen Excel-Fenster");

      if (Process.GetProcessesByName("WINWORD").Length != 0) throw new Exception("Word inzwischen belegt");
      dynamic created = Activator.CreateInstance(Type.GetTypeFromProgID("Word.Application", true)!)!;
      if ((int)created.Documents.Count != 0) throw new Exception("Word inzwischen belegt");
      word = created;
      doc = word.Documents.Add();
      word.Visible = true;
      var target = OfficeWindow.Inspect((nint)(int)doc.ActiveWindow.Hwnd) ?? throw new Exception("Word-Fenster fehlt");
      Check(target.App == "WINWORD" && (string)doc.Content.Text == "\r" && target.Target() is { Word: true },
        "Freies Ende im eigenen Word-Dokument");

      long now = 0;
      var session = new Session(() => now);
      Suggestion Preview()
      {
        session.Observe(source);
        now += 280;
        session.Observe(target);
        return session.Current ?? throw new Exception("Excel-Vorschau am Word-Ziel fehlt");
      }

      var old = Preview();
      Check(old.From.At(workbook, "Messreihe", "A1:C4") && old.From.Data.Series == 2 &&
        old.From.Data.Values[0, 1] == 44 && old.To.Word, "Zwei Datenreihen mit Ausgangswert 44");
      sheet.Range["C2"].Value2 = 49;
      now += 200;
      session.Observe(target);
      Check(ReferenceEquals(old, session.Current), "Kein Austausch der Vorschau innerhalb des Prüfintervalls");
      now += 900;
      session.Observe(target);
      Check(!session.Prepared && session.Current == null && session.Pin(old) == null,
        "Geänderter Wert entwertet die alte Vorschau am gleichen Word-Ziel");

      var current = Preview();
      Check(current.To == old.To && current.From.Data.Values[0, 1] == 49 && old.From.Data.Values[0, 1] == 44,
        "Erneute Auswahl enthält 49 bei unverändertem Word-Ziel");
      var input = session.Pin(current) ?? throw new Exception("Aktualisierte Quelle nicht verfügbar");
      var report = ParallelPlan.Prepare(input, default).Items.Single(i => i.Kind == TaskKind.Brief).Body;
      Check(report.Contains("Nord   +19,0 MWh") && report.Contains("Süd   -4,0 MWh") &&
        !report.Contains("+14,0 MWh"), "Bericht verwendet die neuen Differenzen");

      // The pinned report remains a copy. The live preview must expire instead
      // of following an unrelated selection, even before the next timer tick.
      sheet.Range["E2"].Select();
      Check(session.Pin(current) == null && !session.Prepared && session.Current == null,
        "Neue Auswahl sperrt die alte Freigabe sofort");
      Check((string)book.FullName == workbook && (string)sheet.Range["E2"].Value2 == "Eigene Notiz" &&
        (string)doc.Content.Text == "\r" && (double)sheet.Range["C2"].Value2 == 49,
        "Notiz, aktualisierter Wert und leeres Word-Dokument erhalten");
      book.Save();
      var review = new TextReview(new EditorFile(output), report, Environment.TickCount64 + 120000);
      Check(review.Claim() && !review.Claim(), "Einmalige Freigabe für den lokalen Export");
      review.Commit(() => true);
      Check(File.ReadAllText(output, new UTF8Encoding(false, true)) == report, "Gespeicherten Bericht erneut gelesen");
      return 0;
    }
    finally
    {
      try
      {
        if (doc is {} blank && (string)blank.Content.Text == "\r") blank.Close(0);
        if (word is {} app && (int)app.Documents.Count == 0) app.Quit(0);
      }
      finally
      {
        if (book != null) book.Close(false);
        if ((int)excel.Workbooks.Count == 0) excel.Quit();
      }
    }
  }
}
