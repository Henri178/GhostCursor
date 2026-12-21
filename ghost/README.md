# GhostCursor

GhostCursor ist eine Windows-Erweiterung für diesen Opensky-Fork. Das Fenster lässt sich auch einzeln starten. Es nutzt die installierten Desktop-Anwendungen von Microsoft Office.

## Neu in der Version 0.2

Starte über **npm run ghost:start** aus diesem Fork, um die Verbindung mit Opensky zu nutzen. Die eigenständige EXE arbeitet lokal. Im verbundenen Modus übergibt Opensky abgeschlossene Antworten als Text an GhostCursor. Die Übernahme vorhandener Antworten ist unter „Quellen und Gedächtnis“ abschaltbar. GhostCursor erhält keine Screenshots. Automatische Modellanfragen sind separat zuschaltbar und können Kosten oder Kontingent verbrauchen.

## Ausprobieren

[Ältere Version 0.1 · GhostCursor.exe](https://github.com/Henri178/GhostCursor/releases/download/ghostcursor-v0.1.0/GhostCursor.exe) benötigt die .NET 10 Desktop Runtime und die jeweiligen lokal installierten Office-Anwendungen. Die Datei enthält die Erweiterung und startet ohne Opensky. Sie ist unsigniert. Für den Start aus dem Opensky-Menü baue diesen Fork wie unten beschrieben.

1. Starte GhostCursor über das Opensky-Menü oder öffne **GhostCursor.exe**. Klicke einmal auf **Vorschläge aktivieren**.
2. Trage beispielsweise die folgenden Werte in Excel ein. Markiere A1 bis B5 einschließlich der Überschriften.
3. Sobald die kleine Leiste „Auswahl erkannt“ meldet, wechsle direkt zu PowerPoint. Ein Entwurf ist bereits vorbereitet.
4. Überprüfe den Zielhinweis, wähle bei Bedarf eine andere Darstellung und klicke auf **Übernehmen** oder **Verwerfen**. Belegte Folien behalten ihren Inhalt. In diesem Fall fügt GhostCursor eine Folie danach ein. Du speicherst die Präsentation selbst.

| Quartal | Umsatz |
|---|---:|
| Q1 | 13 |
| Q2 | 27 |
| Q3 | 21 |
| Q4 | 33 |

![Vorschlag für eine Zeitreihe](Vorschlag.png)

## Was die Vorschläge auslöst

| Auswahl und Ziel | Entwurf |
|---|---|
| Excel → PowerPoint | Bearbeitbare Linie, Säulen, Balken oder Tabelle |
| Excel → Word mit Einfügemarke am Dokumentende | Bearbeitbare Tabelle |
| Mehrere Absätze im Haupttext von Word → PowerPoint | Folie mit den markierten Stichpunkten |
| Eine Excel-Spalte mit Texten → PowerPoint | Liste mit den ausgewählten Texten |

Für Diagramme eignen sich zwei bis 40 Zeilen mit bis zu fünf Zahlenreihen. Eine zusätzliche erste Spalte kann Kategorien oder Jahre enthalten. Fehlende Zahlen, ausgeblendete Bereiche und verbundene Zellen können einen Vorschlag verhindern. Bei mehr als elf Datenzeilen entfällt die Tabellenoption auf Folien. Listen umfassen zwei bis acht kurze Einträge. Sehr lange Beschriftungen können in der Vorschau gekürzt sein.

## Vorhersage und Datenschutz

Ein lokaler Klassifikator berechnet anhand von Zeitbezug, Beschriftungslänge, Anzahl der Datenpunkte und Anzahl der Reihen die Reihenfolge der Darstellungen. Die Ausgangsbeispiele in Intent.cs sind von Hand entworfen. Übernommene Darstellungen beeinflussen ähnliche Vorschläge in derselben Sitzung. Die Zuordnung von Quell- und Zielprogramm folgt festen Regeln. Derzeit gibt es keine allgemeine Vorhersage für beliebige Programme.

Nach Aktivierung prüft die Erweiterung das aktive Fenster und liest über die native Office-Schnittstelle ausgewählte Werte, Bereichsangaben, Beschriftungen und Informationen zur aktiven Datei und Folie. Sie verarbeitet auch die Ergebnisse ausgewählter Formeln. Die Auswahl und die Vorschau bleiben im Arbeitsspeicher. Ein direkter Wechsel zum Ziel ist für bis zu 45 Sekunden nach Verlassen der Quelle vorgesehen. Ein kurzer Fokuswechsel über die Taskleiste oder den Windows-Fensterwechsler wird bis zu 1,2 Sekunden toleriert. Ein Wechsel zu einem fremden Programm, Pause oder Beenden verwirft den Kontext. Beim Einfügen überprüft GhostCursor Quelle und Ziel erneut. Die Übernahme fügt eine Kopie ein. Die Daten bleiben unabhängig vom Original.

Die Erweiterung nutzt kein Mikrofon, liest keine Zwischenablage und macht keine Bildschirmaufnahmen. Nur „Kopieren“ ersetzt den Inhalt der Zwischenablage. Bei aktivierter KI gehen ausgewählte Texte an den verbundenen Dienst. Separat aktivierte Opensky-Funktionen und die Speicher- und Synchronisationseinstellungen von Office sind davon unabhängig. Die Erweiterung startet bei jedem Öffnen pausiert. Das X beendet sie. Es gibt keinen automatischen Systemstart.

## Entwicklung

Für die eigenständige App benötigst du das .NET 10 SDK und Windows. Die gebaute Ausgabe setzt die .NET 10 Desktop Runtime voraus.

~~~powershell
dotnet publish ghost/GhostCursor.csproj -c Release --no-self-contained
dotnet run --project ghost/Tests/GhostChecks.csproj -c Release
~~~

Der Testlauf simuliert unter anderem den Wechsel über die Taskleiste, veränderte Zielpositionen und den Ablauf eines Vorschlags ohne Zugriff auf Office. So erzeugst du separat die einzelne EXE für Windows x64.

~~~powershell
dotnet publish ghost/GhostCursor.csproj -c Release -r win-x64 --no-self-contained -p:PublishSingleFile=true -p:DebugType=None -o ghost/bin/standalone
~~~

Die Ausgabe für das Opensky-Menü liegt unter ghost/bin/Release/net10.0-windows/publish. Für den integrierten Start zusätzlich Node 24 verwenden.

~~~powershell
node scripts/check-lockfile.js
npm ci --ignore-scripts
npm run ghost:build
npm run check
node scripts/ghost-smoke.js
npm run ghost:start
~~~

Für die folgenden Integrationstests Excel, PowerPoint und Word vorher schließen. Die Tests erzeugen temporäre Inhalte in neuen Dokumenten, wechseln den Fensterfokus und schließen ihre eigenen Dokumente ohne Speichern.

~~~powershell
dotnet run --project ghost/Tests/GhostChecks.csproj -c Release -- --office
dotnet run --project ghost/Tests/GhostChecks.csproj -c Release -- --office --timer
~~~

Der zweite Lauf verwendet den echten Timer und die Schaltflächen der Leiste. Die Testdaten sind künstlich. Diese Tests messen die technische Funktion. Sie sagen nichts darüber aus, wie oft eine Person den Vorschlag im Alltag nützlich findet.
