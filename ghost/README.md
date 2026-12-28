# GhostCursor 0.5.0 für Windows

Für den aktuellen Quellcode siehe die [Anleitung zur Vorschau](ENTWICKLUNG.md), die [optionale Browser-Erweiterung](browser/README.md) und die [Praxistests](PRAXISTEST.md). Diese Seite beschreibt den bisherigen Download.

Starte **GhostCursor-Opensky-x64.exe** unter Windows x64 mit der .NET 10 Desktop Runtime. Die portable Testversion ist unsigniert. Beende eine bereits laufende Opensky-Instanz zuerst über das Tray. Die App verwendet dein bisheriges Opensky-Profil. Der Assistent und die Vorschläge laufen in getrennten Prozessen mit gemeinsamem Start, Tray und Beenden. Ein Klick auf das blaue Logo öffnet den Assistenten. Über **GhostCursor** im Tray kommst du zurück. Das X der GhostCursor-Leiste beendet beide Teile.

<img src="Start.png" width="360" alt="Start mit ausgeschalteter automatischer Übermittlung"> <img src="Quellen.png" width="360" alt="Geöffnete Einstellungen zu Datenquellen und Gedächtnis">

## Erste Schritte

1. Öffne **Quellen und Gedächtnis → Datenquellen**. Hier findest du auch **KI und Sprache**. Schalte nur Quellen ein, die du verwenden möchtest. **An ChatGPT senden** auf der Startseite erlaubt automatische Modellanfragen und ist zunächst aus.
2. Unter **Gedächtnis** legst du den Arbeitsbereich fest. **Kontext verbinden** verknüpft passende Ausschnitte kurzfristig. **Aus Entscheidungen lernen** merkt sich Kategorien und Häufigkeiten lokal je Projekt.
3. Wähle **Gestaltung und Ton → Darstellung** für Stil, Länge und Ansprache oder **Profil und Skills** für eine persönliche Empfehlung.
4. Klicke **Vorschläge aktivieren**, markiere eine Tabelle in Excel und wechsle zur gewünschten PowerPoint-Folie. Erst **Übernehmen** fügt das Diagramm ein. Für diesen Ablauf brauchst du beide Office-Desktopprogramme.

Mit **Weitere Programme** kann GhostCursor Chat-, Notiz- und Design-Apps unterscheiden und kurze Nachrichten, Aufgabenlisten oder Designbriefings vorbereiten. Wiederholte Wechsel können die Vorbereitung schon vor dem nächsten App-Wechsel auslösen. Aus einer Gestaltungsvorgabe lassen sich etwa Maße, Farbcodes und Schriften übernehmen. Das funktioniert bei erkannten Programmen und zugänglicher Textauswahl. Diese zusätzlichen Quellen bleiben lokal. Du kannst einen Entwurf kopieren. Eine automatische Bearbeitung der Designdatei findet nicht statt.

## Gestaltung und Kontext

[Persönliche Vorlieben aus ChatGPT übernehmen](Profil.md) · Kopierbare Anfrage und optionaler Codex-Skill

Die Gestaltung wird lokal je Konto und Projekt gespeichert, unabhängig vom optionalen Lernen. **Gestaltung zurücksetzen** löscht die Stilwahl separat.

- **Office** verwendet bei Diagrammen die Akzentfarben der PowerPoint-Vorlage. **Editorial** verwendet Petrol und Georgia für Akzente. **Studio** verwendet Violett und Aptos. Editorial und Studio betonen bei mehrzeiligen PowerPoint-Textfolien die erste kurze Aussage, färben Diagrammreihen und gestalten Tabellen in PowerPoint und Word mit kontrastierendem Kopf, leicht wechselnder Zeilenfarbe und rechtsbündigen Zahlen. Die Miniatur bleibt eine schematische Vorschau. Die Excel-Quelle bleibt unverändert.
- **Kernaussagen** begrenzt lokale Textauszüge auf drei, vier oder fünf Punkte. Die Mailansprache kannst du persönlich oder förmlich wählen. Wenn du die eigene Gestaltung für KI-Entwürfe freigibst, erhält der Anbieter bei der Überarbeitung feste Vorgaben zu Ton, Stil und Umfang. Diese Option funktioniert auch ohne verknüpfte Quellen. Die Umsetzung hängt vom Modell ab. Kontrolliere das Ergebnis vor dem Einfügen.
- Bei ChatGPT über Opensky fragt **Meine Codex-Skills prüfen** den aktiven Codex-App-Server nach verfügbaren Skills. Die Auswertung nutzt ausschließlich Namen und Beschreibungen aktivierter Skills. Sie zeigt Bereiche wie Folien und Tabellen an. Nur eindeutige Vorgaben in persönlichen Skill-Beschreibungen können einen Stil vorschlagen. Widersprüche fallen weg. Das Vorhandensein eines Design-Skills sagt noch nichts über deinen Geschmack aus. Es werden weder Skripte gestartet noch beliebige Skill-Anweisungen übernommen.
- Wenn deine Vorlieben nur in ChatGPT gespeichert sind, kannst du eine kurze Zusammenfassung in der Leiste einsetzen und **Text lokal auswerten** wählen. Unterstützt wird beispielsweise „Stil = Editorial, maximal 3 Punkte, Ton = formal“. Gültig sind Office, Editorial oder Studio, 3 bis 5 Punkte und beispielsweise Du oder Sie. Der Text wird beim Auswerten verworfen. Prüfe die Vorschau und wähle **Vorschlag übernehmen**. Es gibt keinen automatischen Import von Chats oder der vollständigen ChatGPT-Erinnerungen.
- Mit **Kontext verbinden** verknüpft die Leiste maximal drei thematisch passende Quellen aus Browser, Editor, Word und abgeschlossenen Opensky-Antworten. Mindestens zwei gemeinsame Schlüsselwörter sind erforderlich. **Quellen** zeigt einen lokalen Entwurf mit einer Aussage je Quelle. Ein Wechsel zu PowerPoint bereitet Stichpunkte vor, der Wechsel zu Outlook einen Mailentwurf. Ohne passenden Zusammenhang bleibt es beim Einzelentwurf. Mail, Code, Dateien und zusätzliche Apps sind keine Quellen dieser Verknüpfung.
- Die Zuordnung läuft 45 Sekunden nach der letzten Beobachtung einer Quelle ab. Pause, ein nicht unterstütztes Fenster oder ein Wechsel des Anbieters beendet den Zusammenhang. Eine neue Markierung kann eine alte ersetzen. Verknüpfte Entwürfe werden nicht an das Modell übermittelt. Nur bei freigegebenen Opensky-Antworten und aktivierter Kontextfunktion kann die Leiste das aktuelle Entwurfsziel mit Opensky teilen. Bei einer passenden Folgeantwort auf „Bitte kürzer“ kann die Leiste das Ziel übernehmen. Frühere Ausschnitte werden der Anfrage nicht hinzugefügt.

<img src="Gestaltung.png" width="388" alt="Gestaltung pro Projekt mit Stil, Anzahl der Kernaussagen und Mailton">

## Geeignete Abläufe

| Ausgangspunkt                                                                | Vorbereitung                                                     | Prüfung vor der Übernahme                                                 |
| ---------------------------------------------------------------------------- | ---------------------------------------------------------------- | ------------------------------------------------------------------------- |
| Recherche im Browser, Opensky-Auswertung und eigene Notiz zum selben Projekt | Eine Aussage pro Quelle für Folie, Mail oder Dokument            | Stimmen Zahlen, Quellen und Einschränkungen?                              |
| Quartalswerte in Excel, danach PowerPoint oder Word                          | Bearbeitbares Diagramm oder Tabelle mit der gewählten Gestaltung | Einheit, Achse, Folie und Platzbedarf                                     |
| Besprechungsnotizen und Wechsel zu Outlook                                   | Mail, Aufgaben oder Terminvorschlag                              | Termin, Zusagen und Empfänger selbst ergänzen                             |
| Kreativbriefing mit mehreren Varianten                                       | Gleiche Gestaltungsregeln für zusammengehörige Entwürfe          | Bilder, komplexe Folienlayouts und Markenrichtlinien gesondert beurteilen |

## Weitere Funktionen

- Opensky erkennt bei eindeutigen Fragen lokal ein Ziel wie Folie, Mail oder Aufgabenliste. Die Frage selbst wird nicht an die Leiste übergeben.
- **Weitere Programme** erweitert die Erkennung auf Vordergrundprogramme mit zugänglicher Windows-Textauswahl. Diese Texte bleiben lokal. Die App überspringt Passwortfelder und bestimmte Passwortmanager und Terminals. Sie kann sensible Inhalte nicht zuverlässig erkennen. Aktiviere die Funktion nur im passenden Arbeitsumfeld.
- **Leere Textfelder** erlaubt die Übernahme mit der Schaltfläche **Feld ausfüllen**. Wechsle von einer Markierung in ein leeres Textfeld und prüfe das Ziel. GhostCursor kontrolliert das aktive Fenster, die Feldkennung und den leeren Inhalt vor dem Einfügen. Es sendet keine Eingabetaste. In Browsern muss das Feld Teil einer Webseite sein. Die Ziel-App oder die Webseite kann eingefügte Inhalte sofort verarbeiten oder synchronisieren. Falls keine sichere Zuordnung möglich ist, nutze **Kopieren**.
- **In Outlook öffnen** zeigt in einem bereits laufenden klassischen Outlook eine neue Nachricht oder einen vorläufigen Termin. Die Vorschau enthält keine Empfänger. GhostCursor verschickt und speichert nichts automatisch. Outlook kann eigene Entwürfe synchronisieren.
- Du kannst drei getrennte Arbeitsbereiche verwenden. Unter **Gedächtnis → Lernprofil ansehen** siehst du die Gewichtung deiner Entscheidungen und kannst das gewählte Lernprofil löschen. Ein Projektwechsel schaltet das Lernen wieder aus.
- Bei **Pause** zeigt die Leiste, wie oft du bei Texten und Dateien den ersten Vorschlag oder eine Alternative gewählt oder einen Entwurf verworfen hast. Ignorierte Vorschläge zählen nicht. Die Sitzungsbilanz wird nicht gespeichert und misst keine allgemeine Vorhersagegenauigkeit.

Alle neuen Freigaben sind anfangs ausgeschaltet. Die allgemeine Erkennung kann auch private Markierungen betreffen. Nur du entscheidest, welche Quellen und Ziele du verwenden möchtest.

## Mit dem bestehenden Konto arbeiten

Beim Start mit ChatGPT wird die Codex-Anmeldung geprüft. Opensky erzeugt eine installationsspezifische pseudonyme Kennung aus der Nutzer-ID oder der Anmeldeadresse, den verfügbaren Konto- und Arbeitsbereichskennungen und einer lokalen Zufallsdatei. Die Leiste erhält nur die Kennung. Lernwerte und Gestaltung verwenden getrennte Dateien pro Konto und Projekt unter %LOCALAPPDATA%/GhostCursor. Ohne bestätigte ChatGPT-Identität verarbeitet die Leiste nur lokale Eingaben und speichert keine Profildaten. Sobald du angemeldet bist, starte die Leiste neu. Andere Anbieter und der lokale Modus verwenden das Windows-Profil. Nach einem externen Kontowechsel die Leiste neu starten. Die Leiste prüft den verbundenen ChatGPT-Nutzer vor der KI-Anfrage und beim Übernehmen einer fertigen Antwort. Ein erkannter Wechsel stoppt die Übergabe und erfordert eine neue Aktivierung. Die Trennung ersetzt keine separaten Windows-Benutzerkonten.

- **Quellen und Gedächtnis** legt fest, was verarbeitet wird. Die Erkennung beginnt erst mit „Vorschläge aktivieren“. Zusätzliche Mail-, Kalender- und Speicheroptionen sind anfangs aus.
- **Antworten des Assistenten** verwendet eine fertige Modellantwort direkt. Stelle Opensky eine Frage oder nutze eine vorhandene Analyse während der aktiven Sitzung. Wechsle anschließend zu Word oder PowerPoint. GhostCursor erhält den Antworttext und erstellt daraus sofort Varianten. Es übernimmt keine alten Chats, Rohbilder, Audioaufnahmen, Aktionsprotokolle oder Fenster aus dem eingeschränkten Einzelfenstermodus.
- **Mit ChatGPT** oder die entsprechende Anbieterschaltfläche überarbeitet einen Entwurf. Die Anfrage enthält den zugrunde liegenden Text bis 4.000 Zeichen und die gewünschte Aufgabe. Das Original bleibt wählbar. Ein Fehler lässt den lokalen Entwurf stehen. Das angezeigte Modell stammt aus der verwendeten Verbindung.
- **An ChatGPT senden** oder der entsprechende Schalter für deinen Anbieter ist optional. Ist die Option aktiviert, kann eine geeignete, stabile Textmarkierung schon während der Arbeit an den angezeigten Anbieter gehen, auch ohne App-Wechsel. Dafür kann Kontingent oder API-Guthaben anfallen. Ausgewählte Outlook-Mails und bereits vorhandene Opensky-Antworten werden nur auf gesonderten Klick erneut gesendet. Dateilisten, Kalenderentwürfe und Excel-Zahlentabellen bleiben lokal. Private Texte nur markieren, wenn die gewählten Freigaben dazu passen. Der Filter für offensichtliche Geheimnisse ist unvollständig.
- Die Zugangsdaten bleiben im Opensky-Prozess. Die KI-Erweiterung verwendet den verbundenen Textanbieter und das gewählte Modell. Ohne aktive Anbieterauswahl kann die Standardverbindung ChatGPT eine vorhandene Codex-Anmeldung nutzen. Für eine neue Anmeldung öffne die KI-Einstellungen von Opensky. Reine Live-Verbindungen und benutzerdefinierte Gateways unterstützen die direkte Entwurfsanfrage derzeit nicht. Ein Anbieterwechsel kann die Leiste pausieren.

![Vorschau](Entwurf.png)

## Was automatisch vorbereitet wird

| Kontext                           | Vorschlag                                                                                                           |
| --------------------------------- | ------------------------------------------------------------------------------------------------------------------- |
| Webtext → Word oder Editor        | Kurzfassung, Aufgaben, Notiz, ggf. Textkorrektur                                                                    |
| Webtext → Word → PowerPoint       | Stichpunkte als bearbeitbares Textfeld                                                                              |
| Outlook → Kalender                | Termin aus eindeutiger Tages- und Uhrzeitangabe, optionaler Abgleich mit dem Outlook-Standardkalender und ICS-Datei |
| Outlook oder Wechsel zu Outlook   | Antwort auf die ausgewählte Nachricht oder Mailentwurf aus den vorher markierten Informationen                      |
| Fehlermeldung → VS Code           | Lokale Diagnose bei erkannten Fehlermustern, optional Modellvorschlag                                               |
| Explorer                          | Ordnerplan nach Dateityp, keine Verschiebung                                                                        |
| Explorer → Blender oder Photoshop | Importliste mit vollständigen lokalen Bildpfaden für die unten verlinkten Skripte                                   |

Markiere Text in Chrome, Edge, Firefox, Brave, Vivaldi, VS Code, Word, Outlook oder Editor. Die Auswahl muss für Windows UI Automation im Vordergrund verfügbar sein. Insbesondere Browser und Editoren stellen sie je nach Version und Bedienungshilfen nicht immer bereit. Bei der Prüfung in VS Code war die Einstellung `editor.accessibilitySupport` auf `on` gesetzt. Seit 0.2.1 erkennt GhostCursor auch tiefer verschachtelte Editorfelder und prüft das zugehörige Fenster vor dem Lesen. Für Explorer wähle bis zu 40 Dateien in einem eindeutigen Fenster. Die Vorschau zeigt eine Momentaufnahme. „Text kopieren“ ersetzt den Inhalt der Zwischenablage. Für direktes Einfügen in Word steht die Einfügemarke am Dokumentende. Für PowerPoint nutze die normale Folienansicht. Einige Entwürfe bieten ausschließlich Kopieren oder Speichern. Es gibt keinen automatischen Versand, Datei-Umzug, Code-Aufruf oder Kalendereintrag.

Die Terminerkennung nutzt die lokale Zeitzone, ausgeschriebene Wochentage, heute, morgen, übermorgen sowie TT.MM.JJJJ oder ISO-Datum. Ohne genannte Dauer nimmt sie 30 Minuten an. Prüfe Datum, Dauer und Zeitzone vor dem Import. Das optionale Lesen einer ausgewählten Nachricht und die Prüfung von belegten Zeiten erfordern bereits laufendes klassisches Outlook. Die Prüfung umfasst den Standardkalender, keine Teilnehmerkalender. Eine Alternative wird nur für denselben Tag bis 18 Uhr gesucht. Die ICS-Datei enthält den ursprünglich erkannten Termin als vorläufigen Entwurf ohne Empfänger.

## Bildreferenzen und Ebenen

Wähle lokale PNG-, JPEG- oder TIFF-Dateien im Explorer und wechsle zur Zielanwendung. Mit „Liste speichern“ erzeugst du eine Textdatei mit den vollständigen Pfaden. Öffne nur eigene geprüfte Listen.

- In Blender im Arbeitsbereich Scripting [GhostCursor.py](Import/GhostCursor.py) öffnen, ausführen und die Liste wählen. Das Skript importiert Referenzbilder in eine neue Sammlung.
- In Photoshop über Datei → Skripten → Durchsuchen [GhostCursor.jsx](Import/GhostCursor.jsx) auswählen. Die Liste erzeugt nach Bestätigung ein ungespeichertes Dokument mit einer Ebene pro Bild. Vorher alle betreffenden Bilder schließen. Verwende Bilder mit passenden Größen und Farbmodi.

## Beispiel mit Excel

1. Starte GhostCursor über das Opensky-Menü oder öffne **GhostCursor.exe**. Klicke einmal auf **Vorschläge aktivieren**.
2. Trage beispielsweise die folgenden Werte in Excel ein. Markiere A1 bis B5 einschließlich der Überschriften.
3. Sobald die kleine Leiste „Auswahl erkannt“ meldet, wechsle direkt zu PowerPoint. Ein Entwurf ist bereits vorbereitet.
4. Überprüfe den Zielhinweis, wähle bei Bedarf eine andere Darstellung und klicke auf **Übernehmen** oder **Verwerfen**. Belegte Folien behalten ihren Inhalt. In diesem Fall fügt GhostCursor eine Folie danach ein. Du speicherst die Präsentation selbst.

| Quartal | Umsatz |
| ------- | -----: |
| Q1      |     13 |
| Q2      |     27 |
| Q3      |     21 |
| Q4      |     33 |

![Vorschlag für eine Zeitreihe](Vorschlag.png)

## Was die Vorschläge auslöst

| Auswahl und Ziel                                   | Entwurf                                         |
| -------------------------------------------------- | ----------------------------------------------- |
| Excel → PowerPoint                                 | Bearbeitbare Linie, Säulen, Balken oder Tabelle |
| Excel → Word mit Einfügemarke am Dokumentende      | Bearbeitbare Tabelle                            |
| Mehrere Absätze im Haupttext von Word → PowerPoint | Folie mit den markierten Stichpunkten           |
| Eine Excel-Spalte mit Texten → PowerPoint          | Liste mit den ausgewählten Texten               |

Für Diagramme eignen sich zwei bis 40 Zeilen mit bis zu fünf Zahlenreihen. Eine zusätzliche erste Spalte kann Kategorien oder Jahre enthalten. Fehlende Zahlen, ausgeblendete Bereiche und verbundene Zellen können einen Vorschlag verhindern. Bei mehr als elf Datenzeilen entfällt die Tabellenoption auf Folien. Listen umfassen zwei bis acht kurze Einträge. Sehr lange Beschriftungen können in der Vorschau gekürzt sein.

## Vorhersage und Datenschutz

Der lokale Diagrammklassifikator gewichtet Zeitbezug, Beschriftungen, Zahl der Punkte und Datenreihen. Seine Ausgangsbeispiele sind von Hand entworfen. Die App berechnet mögliche Textentwürfe parallel zur Arbeit und sortiert sie anhand der aktuellen App und der letzten Übergänge. Mit deiner Freigabe vergleicht das Gedächtnis bestätigte und verworfene Vorschläge. Wiederholte Entscheidungen verändern die Reihenfolge und lassen bei genügend Beispielen einen Hinweis auf das wahrscheinliche Ziel erscheinen. Es gibt keine allgemeine Vorhersage für unbekannte Apps.

Standardmäßig ist Lernen aus, auch für die Diagrammauswahl im Arbeitsspeicher. Bei aktivierter Speicheroption schreibt die App IDs von Programmgruppen, Themen und Aktionsarten sowie Zähler nach **%LOCALAPPDATA%/GhostCursor/choices-v1.json**. Projekt 1 und 2 verwenden die Endungen **.project1** und **.project2**. Bei einem verbundenen ChatGPT-Konto kommt eine lokale Kontokennung dazu. Bei aktivem Lernen unterscheidet GhostCursor Diagrammentscheidungen nach Zeitreihe oder Vergleich und nach Anzahl der Datenreihen. Texte, Dateinamen und Pfade gehören nicht zum Lernprofil.

**Lernprofil ansehen → Lernprofil löschen → Jetzt löschen** entfernt den geprüften Stand und schaltet das Lernen aus. Deine Gestaltung bleibt erhalten. Die Zähler werden bei häufiger Nutzung nach und nach geringer gewichtet. Eine Aufschlüsselung nach einzelnen Dokumenten ist ohne Dokumentbezug nicht möglich.

Der Kontext umfasst maximal fünf aufeinanderfolgende Programmgruppen. Er läuft 45 Sekunden nach Verlassen der Auswahl ab. Ein Wechsel zu einer nicht unterstützten Anwendung ohne Freigabe für weitere Apps, Pause oder Beenden verwirft den Kontext. Der Wechsel über die Taskleiste wird kurz toleriert. GhostCursor liest keine Zwischenablage und macht keine eigenen Bildschirmaufnahmen. Die native Office-Funktion liest nach Aktivierung selektierte Zellen einschließlich Formelergebnissen, Bereich und Blatt sowie Angaben zur aktiven Datei und Folie. Sie validiert die Office-Auswahl und das Ziel vor der Übernahme erneut. Die allgemeinen Textentwürfe verwenden die angezeigte Momentaufnahme und prüfen das Einfügeziel. Die Verarbeitung von Anfragen durch den gewählten Dienst, separat aktivierte Opensky-Funktionen und die Speicher- und Synchronisationseinstellungen von Office sind davon unabhängig.

## Entwicklung

Für die eigenständige App benötigst du das .NET 10 SDK und Windows. Die gebaute Ausgabe setzt die .NET 10 Desktop Runtime voraus.

```powershell
dotnet publish ghost/GhostCursor.csproj -c Release --no-self-contained
dotnet run --project ghost/Tests/GhostChecks.csproj -c Release
```

Der Testlauf simuliert unter anderem den Wechsel über die Taskleiste, veränderte Zielpositionen und den Ablauf eines Vorschlags ohne Zugriff auf Office. So erzeugst du separat die einzelne EXE für Windows x64.

```powershell
dotnet publish ghost/GhostCursor.csproj -c Release -r win-x64 --no-self-contained -p:PublishSingleFile=true -p:DebugType=None -o ghost/bin/standalone
```

Die Ausgabe für das Opensky-Menü liegt unter ghost/bin/Release/net10.0-windows/publish. Für den integrierten Start zusätzlich Node 24 verwenden.

```powershell
node scripts/check-lockfile.js
npm ci --ignore-scripts
npm run ghost:build
dotnet build ghost/Tests/GhostChecks.csproj -c Release
npm run check
node scripts/ghost-smoke.js
node scripts/start.js scripts/ghost-window.js --selection
npm run ghost:start
```

Für den portablen Build zuerst **npm run servers** für die lokalen Laufzeiten und danach **npm run ghost:portable** ausführen. Die Prüfroutine kontrolliert Quellcode, Laufzeitdateien und das Sprachmodell. Der optionale Schalter **--live-chatgpt** für ghost-window.js verwendet einen festen Testtext und verbraucht für diesen Test Modellkontingent.

Für die folgenden Integrationstests Excel, PowerPoint und Word vorher schließen. Die Tests erzeugen temporäre Inhalte in neuen Dokumenten, wechseln den Fensterfokus und schließen ihre eigenen Dokumente ohne Speichern.

```powershell
dotnet run --project ghost/Tests/GhostChecks.csproj -c Release -- --office
dotnet run --project ghost/Tests/GhostChecks.csproj -c Release -- --office --timer
```

Der zweite Lauf verwendet den echten Timer und die Schaltflächen der Leiste. Die Testdaten sind künstlich. Diese Tests messen die technische Funktion. Sie sagen nichts darüber aus, wie oft eine Person den Vorschlag im Alltag nützlich findet.
