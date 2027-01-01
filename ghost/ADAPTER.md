# Textziele für GhostCursor

Der [Editor-Adapter](EditorFile.cs) ist ein vollständiges Beispiel für eine neue UTF-8-Datei. Öffne in Parallel eine Textvariante, wähle **Speichern unter …** und den Dateityp **Editor (*.txt)**. Wähle eine neue Datei und prüfe Pfad und Inhalt. **Verwerfen** bricht ab, **Textdatei anlegen** gibt genau diese Ausgabe frei.

## Einen Adapter ergänzen

1. Implementiere [ITextTarget](TextTargets.cs) im Windows-Projekt. `Label` nennt die konkrete Stelle, `Action` die Wirkung des Bestätigens. `Insert(string body, Func<bool> valid)` erlaubt einen vorab festgelegten Vorgang mit Klartext. Beschränke den Adapter auf diesen Vorgang. Eine Mailvorschau hat zum Beispiel keine Versandfunktion.
2. Ermittle das Ziel in [CaptureText](Panel.Text.cs) auf dem Office-Thread. Prüfe App, Prozess, Fenster, Berechtigung und Eindeutigkeit. Verwende bei einer neuen Datei die Dateiauswahl wie in [WorkCommand](Panel.Parallel.cs). Eine Rückgabe aus Modell oder Recherche darf weder das Ziel wählen noch eine Freigabe auslösen.
3. Binde den Adapter an eine `TextReview` mit festem Inhalt und einer Laufzeit von 120 Sekunden. Nur der Bestätigungsknopf der aktuellen Vorschau darf `Claim` aufrufen. `Commit` verbraucht die Freigabe auch bei einem Fehler. Die gemeinsame Generation in [Panel.Placement.cs](Panel.Placement.cs) entwertet alte Aufrufe bei Wechsel und Abbruch.
4. Prüfe `valid()` vor dem Zugriff, nach Wartezeiten und direkt vor dem Schreiben. Prüfe Identität, Sichtbarkeit, Schutz, Belegung und laufende Bearbeitung erneut. Brich bei Unsicherheit ab. Verwende die Schnittstelle der Zielanwendung. Vermeide Fokuswechsel, Tastensimulation, Zwischenablage und Wiederholungen.
5. Ergänze einen erfolgreichen Test und Konfliktfälle in [TargetChecks.cs](Tests/TargetChecks.cs). Der Editor-Test belegt den Pfad nach der Prüfung und kontrolliert den erhaltenen Inhalt. Für Office gibt es zusätzlich [FieldParallel.cs](Tests/FieldParallel.cs).

Der zweite Dateiadapter `DraftFile` verpackt den Text als UTF-8 und Base64 in einer neuen EML-Datei. Der Nachrichtentext kann keine eigenen Kopfzeilen setzen. Die Datei enthält weder Adressen in den Kopfzeilen noch Anhänge. Beide Dateiadapter teilen die Prüfung des Pfads und schreiben in eine neue temporäre Datei im gewählten Ordner. Ein Abbruch vor dem Verschieben verwirft diese Datei.

Für die Hintergrundbearbeitung verwenden `OfficeText` und `SlidePlacement` dieselbe Fensterprüfung. [ForegroundPartner](ForegroundPartner.cs) bindet das aktive Hauptfenster an Fensterklasse, Prozessnummer, Startzeit und Typ. Im Browser und Editor liest diese Prüfung weder Titel noch Feldwerte, URLs oder Pfade. Das Vordergrundfenster ist kein Schreibziel. Der Ablauf prüft es vor dem Zugriff und bei der Rückmeldung erneut.

Der Adapter bindet das Ziel an ein konkretes Office-Fenster. [FieldWindows](Tests/FieldWindows.cs) öffnet sechs Testdateien und prüft je Programm parallele Fenster im selben Prozess. Eine zweite Ansicht derselben Datei bleibt gesperrt. Mit `--field-windows` und dem Pfad zu einem neuen Testordner lässt sich dieser Lauf wiederholen.

[ParallelJob](ParallelJob.cs) hält pro unterstützter Office-App ein geprüftes Ziel ohne Schreibfreigabe im Speicher. Nur das erneute Anzeigen der Vorschau mit anschließendem Klick kann die Ausgabe freigeben. Änderungen, Ablauf und Verwerfen betreffen jeweils die zugehörigen Objekte. Auch bei gleichem Dateinamen darf ein abgelaufener Timer keine neue Vormerkung entfernen.

[ForegroundWatch](ForegroundPartner.cs) läuft vom Freigabeklick bis zum Abschluss der Hintergrundübergabe auf dem Windows-Oberflächenthread. Der Handler merkt nur, ob ein anderes Fenster in den Vordergrund kam. Die Prüfung des aktuellen Fensters auf dem Office-Thread bleibt bestehen. Der automatisierte Lauf mit `--field-focus` und einem neuen Testordner wechselt kurz zwischen zwei eigenen Excel-Fenstern und prüft die Sperre nach der Rückkehr.

Für das Schreiben zwischen zwei Excel-Blättern verlangt [OfficeText](TextTargets.cs) zusätzlich die Identität des aktiven Arbeitsblatts und die unveränderte Zielmappe. Die Leiste fragt während der Vorschau nur den Zustand für die Schaltflächen ab. Die Prüfung vor dem Schreiben ist unabhängig davon. Die Office-Schnittstelle behält die ursprüngliche Zielreferenz und wählt kein anderes Blatt aus.

[ExcelTable](ExcelTable.cs) hält die Werte der Vorschau unabhängig von der Quelle fest. Die Tabelle verwendet eine rechteckige Zuweisung und prüft bei der Rückgabe auch die Datentypen. Der Adapter lehnt gemischte Formate und unpassende Zielgrößen ab. [FieldText](Tests/FieldText.cs) setzt unmittelbar vor dem letzten Zugriff eine Datenregel, eine Notiz, einen Text oder ein anderes Zahlenformat. [FieldReview](Tests/FieldReview.cs) bedient die echte Leiste und prüft die Übergabe in beide Richtungen zwischen Excel und PowerPoint.

Für eine Textzelle oder einen Zahlenbereich prüft [OfficeText](TextTargets.cs) am Zielblatt die Anzahl der Pivot- und Abfragetabellen sowie den Quelltyp und die Ausdehnung jeder Excel-Liste. Zugelassen sind lokale Listen vom Typ `xlSrcRange`. Die Prüfung liest keine benachbarten Zellwerte. Eine freie Zeile oder Spalte als Abstand bedeutet hier einen geometrischen Abstand. Die Zellen dazwischen dürfen belegt sein. Auch ohne Änderung der Listenanzahl prüft der Adapter die Lage vor dem Schreiben erneut. [FieldTour](Tests/FieldTour.cs) vergrößert eine Liste während der letzten Fensterprüfung.

Bei der Prüfung größerer Bereiche kann die Leiste den Auftrag zeilenweise abbrechen. Auch die zweite Prüfung auf Notizen und Kommentare beachtet einen Stopp. Direkt vor der Übergabe prüft die freigegebene Aktion nochmals Fenster, Auftragskennung und Frist. Die Einzelzelle sperrt sowohl klassische Notizen als auch moderne Excel-Kommentare.

Eine geparkte Stelle besitzt keine Schreibberechtigung. [Panel.Jobs.cs](Panel.Jobs.cs) prüft beim Wiederanzeigen den Auftrag, die Frist und den Änderungsstand der Ausgabe einschließlich Beitrag. Auch die Rückkehr zum ursprünglichen Text setzt die Änderungsnummer nicht zurück. Der [Praxistest](PRAXISTEST.md) enthält den Ablauf für beide Richtungen mit einem echten Chromium-Fenster.

Der [Konflikttest für Office](Tests/FieldText.cs) verändert Auswahl, Belegung und Schutz noch während der Prüfung. Er öffnet ausschließlich eigene Testdokumente in Word und Excel. Beende für den Test beide Programme und verwende einen neuen Ausgabeordner.

```powershell
dotnet run --project ghost/Tests/GhostChecks.csproj -c Release -- --field-text ../work/field/text-01
```

## Browser im Hintergrund

Die [Chromium-Erweiterung](browser/README.md) nimmt eine UTF-8-Datei nach eigener Auswahl entgegen. Sie verwendet keine lokale Brücke zu Opensky. Der Worker bindet einen Einmalwert an den Prüftab, die Fensterkennung, den ursprünglichen Tab und das Dokument. Nur das Inhaltsprogramm im isolierten Kontext des Hauptdokuments kennt das konkrete DOM-Element. Nach einem Elementwechsel findet keine neue Suche nach Name oder ID statt. Ein weiterer Schreibversuch erfordert eine neue Feldwahl.

Im normalen Modus bleibt der Prüftab vorn. Nach ausdrücklicher Freigabe für einen Fensterwechsel müssen das Fenster und das Dokument des Prüftabs den Fokus verloren haben. Bei der Option für den Tabwechsel muss der erste andere Arbeitstab im selben aktiven Fenster vorn bleiben. Die Erweiterung kennt seine Kennung und prüft den Tabzustand über die [Tabs-API](https://developer.chrome.com/docs/extensions/reference/api/tabs). Sie greift auf keine Inhalte im Arbeitstab zu. In allen Fällen bleibt der Zieltab inaktiv. Eine Eingabe meldet genau ein `input`-Ereignis. Eine fehlende oder widersprüchliche Bestätigung bedeutet **Bitte prüfe das Formular**.

Ein normaler Textbereich erhält einen Wert. Ein leeres, als mehrzeilige Nur-Text-Eingabe ausgezeichnetes `div` erhält genau einen Textknoten. Der Adapter prüft die tatsächliche Editierbarkeit und die Darstellung von Leerzeichen. Er verwendet weder die Zwischenablage noch simulierte Tastatureingaben. Die vollständigen Bedingungen und die lokale Übung stehen in der [Anleitung](browser/README.md).

Ab Version 0.3 kann ein vorhandener Textbereich eine zusätzliche, explizit bestätigte Leerzeile anbieten. Die Vergleichsfassung bleibt im isolierten Kontext des Zieldokuments. Die Einfügung erfolgt mit `setRangeText` an einer Position ohne Markierung. Das Skript kontrolliert danach das gesamte erwartete Ergebnis. Die Prüfansicht hält die gewählte Quelle getrennt von einer lokalen Überarbeitung. Bei einem Wechsel der Datei oder einer Korrektur verfällt die Zeilenbestätigung.

## Erweiterungen lokal bauen

Mit PowerShell ab 7.3 im Projektordner erzeugt `./scripts/ghost-addons.ps1 -OutputDirectory ../ghost-addons` in einem neuen Ordner die entpackte Erweiterung, eine ZIP und die VSIX für VS Code. Das Skript nimmt nur benannte Dateien auf und prüft beim erneuten Lesen die Hashwerte aller Einträge. Es veröffentlicht nichts. Der [Praxistest](PRAXISTEST.md) beschreibt die Prüfung mit einem eigenen Testprofil.

## Lokales Browserformular

`dotnet run --project ghost/Tests/GhostChecks.csproj -c Release -- --field-edge ../work/field/edge-beispiel` erwartet einen neuen Ordner und öffnet Microsoft Edge in einem separaten Profil. Der Test prüft die Prozesskennung, das Fenster und das leere Textfeld der lokalen Testseite. Er liest beide Felder nach der Änderung und prüft die Zwischenablage anhand der Änderungsnummer. Das Profil bleibt im Testordner.

## Lokal prüfen

`dotnet run --project ghost/Tests/GhostChecks.csproj -c Release` führt die lokalen Prüfungen aus.

Für den Integrationstest müssen Word, Excel und PowerPoint geschlossen sein. Der Test legt eigene Beispieldokumente an. Er kontrolliert nach der Arbeit auch den Prozessabschluss. Für einen rein lokalen Lauf verwende `--field-workspace` mit einem neuen Ausgabeordner.

```powershell
dotnet run --project ghost/Tests/GhostChecks.csproj -c Release -- --field-workspace ../work/field/lokal-01
```

Der folgende Lauf sendet zusätzlich die festen Suchwörter **wind power Germany** an Europe PMC und die öffentlichen Artikelnummern an PubMed. Bei einer kurzen Störung ist eine Wiederholung je Abruf möglich.

```powershell
dotnet run --project ghost/Tests/GhostChecks.csproj -c Release -- --field-parallel ../work/field/beispiel-01
```

## VS Code

Der Windows-Adapter stellt die Datei bereit. Die [optionale Erweiterung](vscode/README.md) verwaltet die Einfügestelle im Editor. `Transfer` verfolgt Änderungen anhand der Textpositionen und Dokumentversion. Mit der Vorschau wird der Text festgehalten. Bei der Freigabe prüft die Erweiterung Dateizustand, Inhalt, Zeitfenster, Dokument, aktive Auswahl und die leere Zeile erneut. Der Schreibzugriff erfolgt als eine versionierte Editoränderung.

Die getrennte Prüfung mit `previewBeside` ist für ausdrücklich tabübergreifende Vormerkungen vorgesehen. Sie bindet den aktiven Editor und die sichtbare Zielansicht in einer anderen Gruppe. Die Zusage gilt einmal für diese Kombination. Ein Wechsel, eine weitere Zielansicht oder ein belegtes Ziel beendet die Prüfung. `TextEditor.edit` erhält die Dokumentversion. Die Erweiterung öffnet das Ziel nicht erneut und speichert keine Datei.

Die [Auftragsverwaltung](vscode/extension.js) nimmt beim Öffnen der Liste je Vormerkung eine Momentaufnahme. Vor der Auswahl und vor dem Auslösen der Aktion vergleicht sie die Identität des Vorgangs, Dokumentversion, Zeile, Quelle, Frist und Prüfstatus. Eine neue Dateiauswahl ersetzt einen bestehenden Auftrag erst nach erfolgreicher Auswahl. Die [Dialogtests](../test/ghost-editor.test.js) spielen verspätete Antworten und Abbrüche durch.

Für den lokalen Test in einer eigenen VS-Code-Instanz zuerst `dotnet build ghost/Tests/GhostChecks.csproj -c Release` ausführen. Der [Integrationstest](Tests/editor.cjs) verwendet den echten Windows-Dateiadapter, ungespeicherte Testdokumente und zwei temporäre Dateien. Er ruft die Einfügungslogik direkt auf. Für die Liste werden nur die beiden Auswahldialoge durch Testantworten ersetzt. Die Bestätigung im modalen Dialog bleibt eine manuelle Prüfung.

```powershell
$testRoot = Join-Path $env:TEMP ([guid]::NewGuid().ToString("N"))
$extension = (Resolve-Path ghost/vscode).Path
$tests = (Resolve-Path ghost/Tests/editor.cjs).Path
code.cmd --verbose --disable-updates --new-window --disable-extensions --user-data-dir "$testRoot/profile" --extensions-dir "$testRoot/extensions" --extensionDevelopmentPath="$extension" --extensionTestsPath="$tests"
```

Zum lokalen Paketbau im Ordner `ghost/vscode` mit installiertem VSCE `vsce package --no-dependencies` verwenden. Die Erweiterung hat keine Laufzeitabhängigkeiten außerhalb von VS Code und Node.js.
