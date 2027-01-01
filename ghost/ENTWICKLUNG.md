# GhostCursor 0.6.0-preview.21 für Windows

Die folgenden Funktionen gehören zum Entwicklungsstand nach [0.5.0](https://github.com/Henri178/GhostCursor/releases/tag/ghostcursor-v0.5.0). Die bisherige Windows-EXE bleibt verfügbar.

Für den lokalen Test brauchst du Windows x64 und die .NET 10 Desktop Runtime. Beende eine bereits laufende Opensky- oder GhostCursor-Instanz über das Tray. Die Vorschau ist unsigniert. Für bearbeitbare Office-Objekte brauchst du die entsprechenden Desktop-Apps, für Diagramme auch Excel. Teste zunächst in einer leeren Datei.

| Startart | Vorgehen |
| --- | --- |
| Ordner für regelmäßige Nutzung | Entpacke die ganze Ordnerfassung einmal an einen festen Ort. Starte **Programm → Opensky.exe**. Lass die Unterordner an ihrem Platz. |
| Einzeldatei bei eigenem portablem Build | Starte **GhostCursor-Opensky-x64.exe**. Sie entpackt das Programm bei jedem Start in einen temporären Ordner. |

Die Vorschau 21 wurde als Ordnerfassung geprüft. Beide Startarten verwenden beim normalen Start dein vorhandenes Opensky-Profil. Der Start über den Ordner war im [lokalen Vergleich mit Vorschau 20](PRAXISTEST.md) schneller. Mit dem X der GhostCursor-Leiste beendest du beide Programmteile.

Beim eigenen Build erzeugt `npm run ghost:portable` nach der [Vorbereitung](README.md) auch den vollständigen Ordner `dist/win-unpacked`. Öffne dort `Opensky.exe`. Zum Verschieben kopiere den gesamten Ordner in ein neues, leeres Verzeichnis. Browser und VS Code verwenden weiterhin separate Erweiterungen.

Die blaue Raute öffnet den Assistenten. Über **Quellen und Gedächtnis → Datenquellen** bestimmst du, welche Auswahlen und fertigen Antworten GhostCursor verwenden darf. Du kannst automatische Anfragen ausgeschaltet lassen.

## Neu in dieser Vorschau

### Auf demselben Blatt neben Excel-Listen arbeiten

Dein Blatt enthält bereits eine mit **Als Tabelle formatieren** angelegte Liste. GhostCursor kann eine freie Stelle auf dem Blatt nutzen. Zwischen der Liste und dem Ziel muss mindestens eine Zeile oder Spalte liegen. Das gilt auch für eine einzelne Notiz.

Steht die Hallenliste in **B3 bis D6**, bleibt Spalte E als Abstand zur Liste. Für einen Ticketbericht mit vier Zeilen und drei Spalten kannst du **F3 bis H6** wählen. Prüfe das Ziel, setze die Auswahl außerhalb des Bereichs und parke es. Während du in Word schreibst, bestätigst du **Nebenbei in Excel**. Wächst die Liste vor der letzten Prüfung bis Spalte E, bleibt der Bericht aus. Prüfe dann eine neue Stelle.

### In Word weiterschreiben, während Excel ein anderes Blatt zeigt

1. Markiere für die vorbereitete Tabelle einen freien Bereich im Blatt **Netzeinspeisung**. Prüfe den Blattnamen, die Adresse und die Werte. Wähle **Ziel parken**.
2. Wechsle in derselben Mappe zum Blatt **Besprechung**. Dort kannst du an derselben Zelladresse eine Notiz eintragen. Lass nur dieses eine Blatt ausgewählt.
3. Wechsle zu Word und öffne in GhostCursor das vorgemerkte Excel-Ziel. Prüfe die Vorschau und bestätige **Nebenbei in Excel**. Die Tabelle geht an die zuvor gewählte Stelle in **Netzeinspeisung**. Das Blatt **Besprechung** bleibt in Excel aktiv.

Das funktioniert auch mit einer einzelnen freien Zelle für Text und mit einer zweiten Arbeitsmappe im Vordergrund. Bleib bis zur Rückmeldung im Arbeitsfenster. Das Zielblatt muss in der Mappe eingeblendet bleiben. Gruppierte Blätter und mehrere Fenster derselben Zielmappe sperren die Übergabe.

GhostCursor prüft nach dem letzten Fensterabgleich auch ausgeblendete Zeilen, Kommentare, Datenregeln und Zahlenformate. In Word berücksichtigt es Kommentare, die über einen leeren Absatz hinweg reichen. Öffne bei einem Stopp eine neue Vorschau. Prüfe vorher das Dokument, da Office einen begonnenen Schreibvorgang noch abschließen kann.

### Eigene Eingaben kurz vor dem Einfügen schützen

GhostCursor prüft den Word-Absatz oder Excel-Bereich nach der letzten Fensterprüfung erneut. Wenn du inzwischen einen Absatz ergänzt oder eine Zelle belegt hast, bleibt deine Eingabe stehen. Bei einer Tabelle reicht eine einzige belegte Zelle, damit die ganze Einfügung ausbleibt. Wähle anschließend ein freies Ziel und prüfe die neue Vorschau.

Bis zum Schreibaufruf prüft die Leiste noch einmal, ob du gestoppt hast, das aktive Fenster gewechselt hat oder die Freigabe abgelaufen ist. Office führt Lesen und Schreiben getrennt aus. Eine Änderung unmittelbar zwischen diesen beiden Schritten bleibt möglich. Bei einer unklaren Rückmeldung sieh im Dokument nach, bevor du es erneut versuchst.

### Ein bestimmtes Ziel wieder öffnen

Wenn mehrere Einfügestellen vorgemerkt sind, kannst du eine davon direkt über die Leiste aufrufen. Gib dazu beispielsweise „Ghost, zeig mir das Excel-Ziel von Auftrag zwei“ ein. Die Vorschau zeigt das ursprünglich geprüfte Ziel. Du kannst im vorderen Fenster bleiben und die Einfügung nach deiner Prüfung freigeben.

| Lokaler Befehl | Was die Leiste zeigt |
| --- | --- |
| Ghost, Word-Ziel anzeigen | Den vorgemerkten Absatz im aktuellen Auftrag |
| Ghost, zeig mir für Auftrag eins das Excel-Ziel | Die Zelle oder den Bereich von Auftrag 1 |
| Ghost, zeig mir das Ziel in PowerPoint | Die geprüfte Einfügestelle für die Folien im aktuellen Auftrag |

Fehlt das genannte Ziel, meldet die Leiste das und lässt die anderen Vormerkungen stehen. Ein abgewiesener lokaler Befehl kann eine offene Vorschau schließen oder eine laufende Einfügung stoppen. Bereits geparkte Ziele bleiben erhalten. Die ursprüngliche Frist läuft weiter. Ein Befehl allein gibt keine Einfügung frei.

### Aus einer Auswahl drei Office-Ziele vorbereiten

1. Markiere in Excel eine Tabelle samt Überschriften und halte sie mit **Parallel** fest. Wähle **Folien**, prüfe in PowerPoint die Einfügestelle und klicke **Ziel parken**.
2. Wähle im selben Auftrag **Tabelle**. Markiere in Excel einen gleich großen freien Bereich, prüfe das Ziel und klicke danach außerhalb des Bereichs. Parke auch dieses Ziel.
3. Öffne **Bericht**, setze in Word den Cursor in einen leeren Absatz und klicke **Textziel prüfen**. Wechsle in einen anderen Absatz. Mit **Ziel parken** stehen jetzt alle drei Ausgaben zur Wahl.
4. Schreibe in Word weiter. Öffne **Excel-Ziel anzeigen**, prüfe Adresse und Werte und bestätige **Nebenbei in Excel**. Öffne den Auftrag erneut. Die Ziele für Word und PowerPoint bleiben bis zu ihrer jeweiligen Frist verfügbar.

Mit **Einfügen stoppen** unterbrichst du nur die laufende Übergabe. Warte, bis Office zurückmeldet, was übernommen wurde, und prüfe das Dokument. Ein bereits begonnener Schritt kann noch abschließen. Während einer Hintergrundübergabe führt auch ein erkannter kurzer Fensterwechsel zum Stopp bei der nächsten Prüfung. **Pause** verwirft alle offenen Aufträge.

### Im Browser einen leeren Absatz ergänzen

Die [Browser-Erweiterung 0.4.1](browser/README.md) kann im **Teambericht** der lokalen Übung den zweiten Absatz füllen. Klicke in die Lücke, öffne GhostCursor, wähle den Bericht und bestätige **Absatz 2**. Mit **Für Tabwechsel freigeben** kannst du im nächsten Tab weiterschreiben. Die Hervorhebungen im Bericht bleiben erhalten. Bei längeren Entwürfen bringt dich **Weiterlesen ↓** zur nächsten Passage. Am Ende steht **Zum Anfang ↑** bereit. Die Erweiterung fügt reinen Text ein. Unterstützt sind einfache, beschriftete Absatzeditoren. Bei Eingriffen der Seite solltest du den Bericht vor einem neuen Versuch prüfen.

### Zeitspannen aus einer Notiz übernehmen

Markiere zum Beispiel „Projekt Testpark morgen von 9 bis 11 Uhr“ in Word. Nach dem Wechsel in eine unterstützte Ziel-App kannst du den **Termin** prüfen. GhostCursor zeigt Anfang, Ende, Dauer und Ortszeit an. Auch „09:15–10:00“, „10.15 Uhr für 45 Minuten“ und „14.15 Uhr für anderthalb Stunden“ werden erkannt. Bei einer einzelnen Uhrzeit ohne Dauer sind 30 Minuten voreingestellt. Bei widersprüchlicher Dauer, Zeitangaben mit mehreren Alternativen, einem Tageswechsel oder einer mehrdeutigen Zeitumstellung entfällt der Vorschlag.

Mit **ICS speichern** exportierst du einen vorläufigen Termin ohne Teilnehmer. Der Kalender enthält einen neutralen Titel und keine Notizen aus dem markierten Text. Wähle eine neue lokale Datei. Nach dem Dateidialog kontrolliert GhostCursor die Freigabe und prüft vor dem abschließenden Speichern erneut, ob der Termin noch in der Zukunft liegt.

Bei **In Outlook öffnen** prüft GhostCursor den neu angelegten Entwurf vor der ersten Änderung. Bereits eingetragene Empfänger, Teilnehmer, Anhänge oder Texte stoppen die Übergabe. Das gilt auch für Empfänger, die während der Vorbereitung hinzukommen. Prüfe ein geöffnetes Entwurfsfenster selbst. Outlook und seine Erweiterungen können den Inhalt anschließend ändern oder speichern.

## Seit Vorschau 13

### Bei der Arbeit in Word und Excel

GhostCursor kontrolliert das Ziel vor dem Einfügen erneut. In Excel bleiben auch leere Zellen mit einer Eingaberegel frei. In Word sind Absätze mit Textmarken und überlappenden Kommentaren gesperrt. Ein Kommentar zum Titel verhindert keinen Bericht weiter unten. Du kannst direkt vorher noch an anderen Stellen weiterschreiben. Kehrst du in den gewählten Absatz oder die Zielzelle zurück, stoppt die Einfügung.

Office bietet für diese Folge einzelner Prüfungen und den Schreibzugriff keine gemeinsame Sperre. Prüfe deshalb nach einer unklaren Rückmeldung das Dokument, bevor du den Auftrag erneut freigibst.

### Entscheidungen pro Projekt ansehen und löschen

Unter **Quellen und Gedächtnis → Gedächtnis** wählst du den Arbeitsbereich. **Aus Entscheidungen lernen** ist zunächst aus. Solange es aus ist, beeinflussen frühere Entscheidungen weder die Reihenfolge der Entwürfe noch die Diagrammwahl. Ein Projektwechsel schaltet das Lernen und die Verknüpfung von Quellen wieder aus. Bei einer ungeklärten ChatGPT-Anmeldung bleibt das Lernen gesperrt.

Mit **Lernprofil ansehen** prüfst du die lokalen Zähler, auch bei ausgeschaltetem Lernen. Die Ansicht zeigt die Gewichtung pro Ausgabeart. Eine Wahl mit mehreren beteiligten Apps zählt hier einmal. Bei häufigen Entscheidungen wird das Gewicht älterer Einträge etwa halbiert. Es gibt keinen Verlauf einzelner Vorgänge.

**Lernprofil löschen → Jetzt löschen** entfernt das angezeigte Profil und schaltet das Lernen aus. Deine Gestaltung und die anderen Projekte bleiben erhalten. Nach einem Projektwechsel oder einer Änderung der Datei musst du den Stand erneut ansehen. Bei einem Schreibkonflikt bleibt die neuere Datei erhalten. Die aktuelle Sitzung kann mit ihren eigenen, vorübergehenden Zählern weiterarbeiten.

### Eine Tabelle als Folienvergleich zeigen

Markiere in Excel die Überschriften und Zahlen gemeinsam. Wechsle zu PowerPoint, öffne **Parallel** und wähle **Folien**. Bei zwei aufeinanderfolgenden Jahren mit derselben Einheit zeigt GhostCursor die Differenzen. Der vorläufige oder endgültige Stand bleibt beim zugehörigen Jahr. Anteile mit Excel-Prozentformat werden in Prozentpunkten verglichen.

| Testpark | 2024 · MWh | 2025 · MWh |
| --- | ---: | ---: |
| Nord | 30 | 44 |
| Süd | 52 | 48 |
| West | 17 | 20 |

<img src="Vergleich.png" width="270" alt="Vorschau der drei Standorte vor der Freigabe"> <img src="Vergleich-Folie.png" width="510" alt="Die in PowerPoint eingefügte Vergleichsfolie auf einem dunklen Folienmaster">

Die erste Folie zeigt +14,0, −4,0 und +3,0 MWh. Die beiden Jahresfolien teilen sich einen Maßstab. Prüfe Beschriftungen und Zahlen in der Vorschau, bevor du die Serie exportierst oder in PowerPoint einfügst. Die Balken und Texte lassen sich einzeln bearbeiten. Sie haben keine Live-Verbindung zur Quelldatei. Die Grafik eignet sich für zwei bis sechs Zeilen mit kurzen, eindeutigen Beschriftungen. Für lange Texte, unklare Skalen oder sehr kleine Balken bleibt die Zusammenfassung erhalten.

Für ein **natives Diagramm** mit eingebetteter Arbeitsmappe wähle direkt in der Datenvorschau **Linie**, **Balken** oder **Säulen**. Prüfe die angezeigte Foliennummer. GhostCursor fügt das Diagramm auf einer **neuen Folie hinter der aktuellen** ein, auch wenn die aktuelle Folie leer ist. Dadurch musst du beim Einfügen keine Excel-Hilfsmappe bedienen. Kurze einzelne Linienreihen können Werte direkt an den Messpunkten zeigen.

### Beim Einfügen anhalten

**Pause** unterbricht einen laufenden Auftrag am nächsten Prüfpunkt. Eine bereits übergebene Office-Aktion kann noch fertig werden. Prüfe vor einem neuen Versuch den Stand im Dokument. Eine angefangene Tabelle bleibt erhalten. GhostCursor prüft die nächste Zelle vor dem Schreiben und stoppt, wenn sie belegt ist. Sobald du eine neue Folie selbst bearbeitest, können auch Teile einer angefangenen Serie stehen bleiben.

## Seit Vorschau 9

### Lokale Texte korrigieren

Klicke in **Parallel** direkt in die Mail, den Bericht oder die Aufgabenliste. Deine Änderung gehört nur zu diesem Text im gewählten Auftrag. Beim Wechsel der Ausgabe bleibt sie erhalten. **Ursprung zeigen** wechselt zur schreibgeschützten Ausgangsfassung. Mit **Meine Fassung zeigen** kehrst du zu deiner Bearbeitung zurück. Vorschau, Einfügung und Export verwenden jeweils die sichtbare Fassung.

Die Quellen, Fundstellen, Tabellen und strukturierten Folien bleiben schreibgeschützt. **Dein Beitrag** ergänzt alle Ausgaben des Auftrags. Ändert sich der für eine geparkte Stelle vorgesehene Text oder der Beitrag, musst du das Ziel erneut prüfen. Eine Änderung an einer anderen Ausgabe lässt die Vormerkung bestehen.

Beim manuellen Anfordern eines KI-Entwurfs geht weiterhin der dafür zugelassene Originaltext an den gewählten Dienst. Deine Korrekturen und der eigene Beitrag bleiben in der lokalen Fassung. **Pause** verwirft alle offenen Aufträge. Speichere benötigte Ergebnisse vorher.

### Ohne Umweg zur richtigen Ausgabe

| Leiste oder Stimme | Wirkung |
| --- | --- |
| Ghost, zeig mir den Bericht von Auftrag zwei | Öffnet die vorbereitete Fassung in Auftrag 2 |
| Ghost, zeig mir die Mail aus Auftrag drei | Wechselt zu dessen lokaler Mail |
| Ghost, nächster Auftrag | Wechselt zum nächsten offenen Auftrag |
| Ghost, vorheriger Auftrag | Geht einen Auftrag zurück |
| Ghost, zeig mir die Aufgaben | Wählt die vorhandene Aufgabenliste |
| Ghost, zeig mir die Tabelle | Öffnet die festgehaltenen Tabellendaten |
| Ghost, zeig mir die letzte Recherche | Zeigt die zuletzt abgeschlossene Suche des Auftrags |
| Ghost, stopp die Recherche für Auftrag fünf | Stoppt nur die laufende Suche des genannten Auftrags |

Die Auftragsnummer bleibt nach dem Löschen eines anderen Auftrags gleich. Die Navigation überspringt entfernte Nummern. Fehlt die gewünschte Ausgabe, bleibt die Auswahl bestehen. Die Befehle erteilen keine Schreibfreigabe und starten keine Recherche.

## Seit Vorschau 8

### Einen Bericht ins Browserformular einfügen

Die [Browser-Erweiterung](browser/README.md) verwendet eine Textdatei aus **Parallel → Speichern unter … → Editor (\*.txt)**. Klicke in ein leeres mehrzeiliges Feld, eine Leerzeile zwischen zwei Absätzen oder den leeren Absatz eines einfachen Editors. Öffne dann die Erweiterung. Im Prüftab siehst du die Website, die Feldbezeichnung, den Feldtyp und nach der Dateiwahl den Text. Mit **Bearbeiten → Änderung prüfen** korrigierst du nur die aktuelle Fassung. Bei einem vorhandenen Text bestätigst du zusätzlich die Zeilen- oder Absatznummer. Wähle die direkte Einfügung, **Beim Wechsel zum Arbeitstab** oder **Beim Wechsel des Fensters**. Für einen freigegebenen Wechsel hast du zwölf Sekunden. Bleibe dann im gewählten Arbeitstab oder in der anderen Anwendung, zum Beispiel Word. Kontrolliere anschließend die Rückmeldung und das Zielfeld. Eine Website kann schon auf die erste Eingabe reagieren.

Die Seite kann auf eine Eingabe sofort reagieren und Daten übertragen. Nutze zuerst das [lokale Übungsformular](browser/README.md#lokale-übung). Die Erweiterung hat eine eigene Freigabe und wird separat installiert. Die Feldübergabe der Windows-Leiste benötigt weiterhin ein fokussiertes Feld.

### Änderungen an der Excel-Quelle

Bei einer laufenden Vorschau in Word oder PowerPoint prüft GhostCursor wiederholt, ob Arbeitsmappe, Blatt, Bereich und Werte noch stimmen. Ändert sich die Quelle, verschwindet die alte Vorschau. Markiere den aktualisierten Bereich neu. Direkt vor dem Festhalten oder Einfügen prüft GhostCursor die Quelle erneut. Die Prüfung verlängert die 45 Sekunden der Vorschau nicht.

Ein bereits festgehaltener Auftrag bleibt eine Kopie. Weitere Änderungen in Excel ersetzen diese Daten nicht automatisch. Prüfe für einen neuen Stand die aktualisierte Auswahl und lege einen eigenen Auftrag an.

## Arbeiten mit mehreren Programmen

### Im anderen Programm weiterschreiben

Wenn du die Einfügestelle in Word oder Excel geprüft hast, wähle im selben Dokument einen anderen Absatz oder eine andere Zelle. Du kannst in einem zweiten Dokument derselben Office-App, in einem anderen Programm oder im Browser weiterarbeiten. Ist etwa Chrome vorn, schreibt **Nebenbei in Excel** den Text in eine einzelne Zelle oder die Tabelle in einen geprüften Bereich. **Nebenbei in Word** ergänzt einen vorgemerkten Absatz. Bei **Nebenbei in PowerPoint** darfst du in Excel, Word, im Browser oder im Texteditor weiterarbeiten. Das andere Fenster muss während des Vorgangs vorn bleiben. Für diese Richtung brauchst du keine Browser-Erweiterung.

### In zwei Dateien derselben App arbeiten

1. Öffne zwei verschiedene Dokumente in Word, Excel oder PowerPoint. Eine zweite Fensteransicht derselben Datei sperrt die Einfügung.
2. Prüfe im ersten Fenster dein Ziel und stelle den Cursor in Word oder Excel danach außerhalb der vorgemerkten Stelle ab. Bei Folien reicht die geprüfte Einfügestelle.
3. Wechsle im selben Programm zum zweiten Dokument. Wähle **Nebenbei in Word**, **Nebenbei in Excel** oder **Nebenbei in PowerPoint**. Die direkte Schaltfläche für das erste Fenster ist jetzt gesperrt.
4. Bearbeite die zweite Datei weiter. Prüfe das Ergebnis in der ersten Datei, bevor du speicherst. Zum Verwerfen reicht weiterhin ein Klick.

### Im zweiten Arbeitsblatt weiterschreiben

Prüfe in Excel die freie Zelle oder den leeren Zahlenbereich auf dem Zielblatt. Wechsle anschließend im selben Fenster auf ein anderes Blatt. Die Schaltfläche **Vom anderen Blatt aus** wird aktiv. Sie schreibt an die ursprüngliche Stelle. Du kannst im zweiten Blatt sogar an denselben Zelladressen arbeiten.

Wechselst du zum Zielblatt zurück, steht wieder die direkte Einfügung zur Verfügung. Beim Umbenennen, Verstecken oder Schützen des Zielblatts musst du die Stelle neu prüfen. Löse gruppierte Blätter vor der Prüfung. Die Vorschau läuft nach zwei Minuten ab.

GhostCursor erkennt die Hauptfenster von Word, PowerPoint, Excel, Chrome, Edge, Brave, Vivaldi, Firefox, VS Code, VSCodium, Editor und Notepad++ anhand des Prozesses und der Fensterklasse. Mit Chromium und Excel wurde der Ablauf unter Windows praktisch geprüft. Einzelne Fenster oder Dialoge können die Prüfung verhindern. Bei einem Konflikt kontrolliere beide Fenster vor einem neuen Versuch.

Jeder Auftrag merkt sich je ein Ziel für Word, Excel und PowerPoint. Jede Vorschau gilt ab der ersten Prüfung zwei Minuten. Bei mehreren Vormerkungen zeigt „Ghost, Ziel wieder anzeigen“ die Auswahl. Eine neue erfolgreiche Prüfung ersetzt die vorherige Stelle für dieselbe App. **Verwerfen** neben einem Ziel entfernt nur diese Vormerkung. Eine Textänderung entwertet alle Ziele dieses Entwurfs. Änderungen an **Dein Beitrag** betreffen den gesamten Auftrag.

Die Befehle funktionieren in der Leiste und bei erkannten lokalen Sprachbefehlen. „Ghost, zeig mir Auftrag zwei“, „Ghost, lieber als E-Mail“, „Ghost, zeig mir den Bericht“ und „Ghost, zeig mir die Folien“ wechseln zu vorhandenen Entwürfen. Mit „Ghost, Ziel parken“ und „Ghost, Ziel wieder anzeigen“ wechselst du zwischen Vorschau und Auftrag. „Ghost, stopp die Recherche“ beendet die Suche des aktuellen Auftrags. Zur Freigabe musst du die Vorschau selbst bestätigen.

### Eine Tabelle nebenbei in Excel eintragen

„Ghost, bitte die Tabelle in Excel hier einfügen“ öffnet die Bereichsvorschau zur Zahlentabelle des aktuellen Auftrags. Das funktioniert auch, wenn der Mailentwurf angezeigt wird. „Ghost, zeig mir die Tabelle“ wechselt nur die Ansicht. Zum Schreiben brauchst du immer die Freigabe in der Vorschau.

1. Halte in **Parallel** eine Zahlentabelle fest und öffne **Tabelle**. Die Schaltfläche nennt die Größe mit Überschriften. Bei drei Standorten und zwei Jahren sind es vier Zeilen und drei Spalten.
2. Markiere auf dem Zielblatt genau so viele zusammenhängende leere Zellen, etwa **J2 bis L5**. Wähle **Ziel prüfen · Excel 4 × 3** oder nutze **Ghost Excel hier**. Prüfe Dateiname, Blatt, Bereich und Zahlen.
3. Klicke im Zielblatt außerhalb des Bereichs. Wechsle etwa zu PowerPoint und wähle **Nebenbei in Excel**. Bleibst du in Excel, wähle **12 Zellen füllen**. Du kannst die Vorschau vorher parken.
4. Eine inzwischen belegte Zelle sperrt den gesamten Eintrag. Kontrolliere bei einer unbestätigten Übergabe das Ergebnis in Excel, bevor du es erneut versuchst.

Die Übernahme schreibt die Beschriftungen als Text und die Werte als Zahlen mit bis zu 15 signifikanten Stellen. Sie übernimmt keine Formeln oder Formatierungen. Nutze das Format **Standard** oder bei Prozentdaten ein einheitliches Prozentformat mit null bis vier passenden Nachkommastellen im Zahlenbereich. Trage freie Beiträge separat ein. Maximal 41 Zeilen einschließlich Kopfzeile, sechs Spalten und 4.000 Zeichen sind möglich.

Halte zu jeder lokalen Excel-Liste mindestens eine Zeile oder Spalte Abstand, auch an den Ecken. Die Prüfung umfasst das Zielblatt, selbst wenn gerade ein anderes Blatt angezeigt wird. Bei Pivot- oder Abfragetabellen und Listen aus anderen Quelltypen bleiben Text und Zahlen auf diesem Blatt gesperrt. Ausgeblendete oder verbundene Zellen, Notizen, Kommentare und Eingaberegeln sperren die Übernahme. Die Zielprüfung benötigt eine Excel-Version mit Unterstützung für moderne Kommentare.

### Excel, Word und mehrere Aufträge

1. Markiere in Excel eine zusammenhängende Tabelle mit Beschriftungen und Zahlen. Öffne **Parallel → Bericht**. Du kannst zwischen Tabelle, Bericht, Folien und Mail wechseln. Die Daten entsprechen dem Zeitpunkt der Auswahl.
2. Setze den Cursor in einen leeren Absatz im Haupttext von Word. Wähle **Textziel prüfen** oder sage **Ghost Word hier**. Ist bei einem Excel-Auftrag die Tabelle oder die Folienserie sichtbar, schlägt der Sprachbefehl den Bericht vor. Bei einem Textentwurf bleiben die sichtbare Fassung und auch ausdrücklich gewählte Fundstellen erhalten. Prüfe Dokument und Text.
3. Schreibe im selben Dokument in einem anderen Absatz weiter. Klicke innerhalb von zwei Minuten auf **Absatz ergänzen**. Ein aktiver, belegter, geschützter oder ausgeblendeter Absatz stoppt den Vorgang. Tabellen und die Änderungsverfolgung werden hier nicht unterstützt.
4. Für einen Bericht oder anderen Text wählst du in Excel eine einzelne leere, sichtbare Standard- oder Textzelle außerhalb einer Tabelle. Nutze **Textziel prüfen** oder **Ghost Excel hier** und wechsle im selben Blatt in eine andere Zelle. Wähle nur ein Arbeitsblatt aus. Erst **Zelle füllen** schreibt den Text. Der gesamte Text landet in einer einzigen Zelle. Du kannst die Spaltenbreite und den Zeilenumbruch danach selbst einstellen.
5. Mit **Ghost Vorschau abbrechen** verwirfst du die aktuelle Einfügestelle. Eine neue Vorschau ersetzt die vorherige. Bei einem Konflikt prüfe das Dokument vor einem neuen Versuch. Die Prüfungen und der einzelne Office-Schreibzugriff sind getrennte Schritte. Gleichzeitige Änderungen im letzten Augenblick können unentdeckt bleiben.

Über **Im Hintergrund** und **+** bei einer weiteren erkannten Auswahl hältst du bis zu vier Aufträge offen. Die Schaltflächen oben wechseln den Auftrag. Jeder hat seinen eigenen Beitrag und eigene Fundstellen. **Löschen** zweimal entfernt den gewählten Auftrag, **Pause** verwirft alle. Eine Modellanfrage und eine sichtbare Einfügevorschau sind jeweils zur selben Zeit möglich. Bei aktiviertem Lernen merkt sich das aktuelle Projekt die verwendeten Ausgabearten als lokale Zähler. Bei Excel unterscheidet es Zeitreihen und Kategorien mit einer oder mehreren Datenreihen. Nach zwei gleichartigen Ausgaben kann die häufigste Variante vorausgewählt werden.

### Öffentliche Literatur

Öffne **Literatur · Europe PMC und PubMed**. Gib selbst ein bis sechs Suchwörter ein, etwa **wind power Germany**. Mit **Suchen** übermittelst du die Suchwörter an Europe PMC bei EMBL-EBI. Für die Textprüfung gehen bis zu zehn öffentliche Artikelnummern an PubMed bei NCBI. **Stoppen** verwirft eine laufende Suche. Du kannst währenddessen an einem anderen Auftrag arbeiten. Öffne danach **Fundstellen** für bis zu drei datierte Abstract-Ausschnitte. Pro Auftrag sind drei erfolgreiche Suchen möglich.

GhostCursor prüft die Wörter in beiden Abstracts. Kennung, Titel und ein ganzer Belegsatz müssen mit [PubMed](https://pmc.ncbi.nlm.nih.gov/tools/get-metadata/) übereinstimmen. Das ist ein Abgleich derselben Veröffentlichung. Ein Treffer entfällt bei einem fehlenden Abgleich. Wenn sich das Erstpublikationsdatum bei Europe PMC und das [elektronische Datum](https://dtd.nlm.nih.gov/ncbi/pubmed/doc/out/250101/el-ArticleDate.html) bei PubMed unterscheiden, siehst du beide. Fehlt bei PubMed der genaue Tag, siehst du nur das Datum von Europe PMC. Der Satzabgleich arbeitet mit Satzzeichen und kann an ungewöhnlichen Abkürzungen oder Formatierungen scheitern.

Zwei verschiedene Auszüge mit gegenläufigen englischen Begriffen können einen nummerierten Prüfhinweis auslösen. Prüfe im Original, ob Messgröße, Zeitraum und Vergleichsgruppe zusammenpassen. Für den gewählten Ausschnitt gibt es die Textvorschau und den Word-Export.

Bei einem vorübergehenden Verbindungsfehler, einer Zeitüberschreitung oder bestimmten Serverfehlern wiederholt GhostCursor den betroffenen Leseabruf einmal. Bei einer vom Dienst angeforderten Pause entfällt diese Wiederholung. **Stoppen** gilt auch während der Wartezeit. Die Suchanzeige unterscheidet fehlende Treffer, fehlende Bestätigung und einen ausgefallenen Dienst.

### Weitere Ziele

Mit **Textziel prüfen** kannst du bei aktivierter Feldübergabe ein fokussiertes leeres Browser-Textfeld prüfen oder einen Mailtext in einem neuen Entwurfsfenster im klassischen Outlook öffnen. Die Mail startet ohne Empfänger. Du kannst auch im Reiter **Mail** über **Speichern unter … → Mailentwurf (*.eml)** eine lokale Datei wählen und **Entwurf speichern** bestätigen. Sie enthält nur den Nachrichtentext und öffnet kein Mailprogramm. Ob die Datei als bearbeitbarer Entwurf geöffnet wird, hängt vom Mailprogramm ab. Für einen Code-Editor wähle **Speichern unter … → Editor (*.txt)**, gib einen neuen Namen ein und prüfe die Dateivorschau. Der [Beispieladapter](ADAPTER.md) beschreibt die Schnittstelle.

Mit der [optionalen VS-Code-Erweiterung](vscode/README.md) kannst du vor dem Export eine leere Zeile im offenen Dokument reservieren. Wähle **GhostCursor: Leere Zeile vormerken → Auf nächsten Export warten** und den Zielordner. Schreibe im selben Dokument weiter. Speichere aus GhostCursor eine neue Datei wie **GhostCursor - Bericht.txt** in diesen Ordner. In VS Code prüfst du den Text über die Statusleiste und bestätigst die Einfügung. Das Zeitfenster beträgt zwei Minuten. Die Freigabe für die Datei und die für den Editor gelten jeweils für einen Vorgang.

Mit **GhostCursor: Zeile auch bei Tabwechsel vormerken** kannst du bis zu vier Dokumente vorbereiten. In Version 0.4 zeigt **GhostCursor: Vormerkungen verwalten** die einzelnen Zeilen und den Fortschritt. Du kannst einen Eintrag abbrechen und im aktiven Dokument bleiben. Über die gesonderte Prüfung für den zweiten Editor lässt sich ein sichtbares Nachbardokument ergänzen.

Im Stil **Office** orientiert sich die Folienserie an der Überschrifts- und Textschrift, der Akzentfarbe und dem linken Titelrand des Zielmasters. Sie übernimmt einfarbige, deckende Masterhintergründe und passt die Schriftfarbe an. Bei anderen Hintergründen verwendet sie Weiß. Grafiken aus dem Master sind ausgeblendet. PowerPoints Textmaße helfen bei der Prüfung des Platzes.

## Seit Vorschau 5

**Weiterarbeiten, bevor GhostCursor einfügt**

1. Öffne eine bearbeitbare Testpräsentation mit mehreren Folien. Aktiviere die Vorschläge und markiere in Excel eine zusammenhängende Tabelle mit Überschriften, Kategorien und zwei Zahlenreihen. Alternativ kannst du einen geeigneten Text markieren.
2. Warte, bis die Auswahl erkannt wird, und wähle **Parallel vorbereiten** bzw. **Parallel**. Der Entwurf bleibt auf dem Stand dieser Auswahl. Für aktualisierte Zahlen musst du sie erneut festhalten.
3. Wechsle zu PowerPoint. Wähle die Folie, nach der die Serie erscheinen soll. Öffne in der Parallelansicht **Folien → Einfügestelle in PowerPoint prüfen**. Prüfe Dateiname, Position, Folien und gegebenenfalls deinen eigenen Beitrag.
4. Wechsle im selben PowerPoint-Fenster auf eine andere Folie und arbeite dort weiter. Die vorgemerkte Position bleibt erhalten. Du kannst die Vorschau **Verwerfen** und eine andere Stelle wählen. Die Entwürfe bleiben verfügbar.
5. Erst der Knopf **3 Folien einfügen** schreibt in die Präsentation. Die Zahl richtet sich nach dem Entwurf. Nach zwei Minuten brauchst du eine neue Vorschau. Speichere die Präsentation wie gewohnt in PowerPoint.

Im freien Opensky-Assistenten kannst du nach Schritt 2 auch tippen oder die deutsche lokale Spracherkennung verwenden. Lass das PowerPoint-Fenster dabei als Ziel geöffnet. Verwende die kurze Anrede **Ghost**.

| Befehl | Wirkung |
| --- | --- |
| Ghost Folien hier | Vorschau für die aktuelle Folie öffnen |
| Ghost Folien nach Folie zwei | Position festlegen, auch wenn du gerade eine andere Folie bearbeitest |
| Ghost, doch hinter Folie fünf | Vorige Vorschau ersetzen |
| Ghost Folien abbrechen | Vorschau verwerfen oder eine laufende Einfügung beim nächsten Prüfpunkt stoppen |

Die Befehle wählen nur eine Position oder brechen ab. Es gibt keine Sprachfreigabe zum Schreiben. Die Zahlen eins bis zwanzig funktionieren als Wörter, größere Zahlen als Ziffern bis 9999. Prüfe die angezeigte Nummer. Bei einer falschen Erkennung kann die Eingabe als normale Assistentenanfrage behandelt werden. Für rein lokale Arbeit nutze die Knöpfe und schalte automatische Modellanfragen aus.

**Grenzen.** Ein verschobenes Ziel, eine geänderte Folienzahl oder ein anderes aktives Dokument können die Einfügung stoppen. Prüfe in diesem Fall die Präsentation. Bei einer Übernahme können einzelne bereits bearbeitete Folien stehen bleiben. Rein optische Änderungen werden nur teilweise erkannt. Die Parallelansicht erstellt bearbeitbare Textfolien. Für ein natives Diagramm nutze den separaten Diagrammvorschlag. Die [Praxistests](PRAXISTEST.md) zeigen die geprüften Abläufe.

## Seit Vorschau 4

**In derselben Präsentation weiterarbeiten.** Wähle eine bereits befüllte Folie als Einfügestelle und bestätige den Vorschlag. Bei einer neuen Folie springt GhostCursor anschließend nicht mehr zum Ergebnis. Die neue Diagrammfolie enthält ein bearbeitbares PowerPoint-Diagramm mit eingebetteter Arbeitsmappe. Bei einer Folienserie kannst du nach Beginn der Einfügung an einer anderen bestehenden Folie im selben Fenster weiterarbeiten. Übernimmst du eine gerade entstehende Folie, stoppt die Serie bei der nächsten Prüfung.

Für den ersten Versuch eignet sich eine eigene Testpräsentation mit mehreren Folien. Bei Umbauten der Folienreihenfolge, einem Fensterwechsel oder einer Fehlermeldung prüfe vor dem nächsten Versuch, was bereits eingefügt wurde.

## Seit Vorschau 3

Bei einer KI-Mail kannst du den Text direkt im Entwurf kürzen. Ab 1.101 Zeichen erscheint ein Hinweis. Der Wechsel zwischen den Varianten erhält deine Bearbeitung. **Dein Beitrag** bleibt ein eigener Abschnitt.

Für einen Jahresvergleich markiere die Bezeichnungen und zwei aufeinanderfolgende Jahre mit derselben Einheit. Ein Beispiel für passende Überschriften ist **2024 · Mrd. kWh** und **2025 · Mrd. kWh (vorläufig)**. GhostCursor zeigt die größten Zu- und Abnahmen der Auswahl. Prozentwerte vergleicht es in Prozentpunkten. Wähle Mengen und Prozentwerte getrennt und blende gefilterte oder verborgene Zellen vor der Auswahl ein, wenn sie dazugehören.

Der [Praxistest](PRAXISTEST.md) beschreibt den Stromvergleich und zwei Versuche mit derselben Testeinladung.

## Parallel arbeiten

Du bereitest eine Präsentation vor und möchtest die Rückmeldung ans Team gleich miterledigen. Probiere den Ablauf mit dieser Beispielmarkierung im Browser oder im Editor.

> Der Pilot erreicht zwölf Standorte. Die Auslastung liegt bei 72 Prozent. Im Mai beginnt die zweite Runde. Bitte die Rückmeldungen bis Freitag prüfen.

1. Aktiviere die Vorschläge. Markiere den Beispieltext und warte kurz. Klicke in der Vorschau auf **Parallel**. So hältst du eine Kopie der Auswahl und gegebenenfalls ihrer verbundenen Quellen bis zum Löschen, Pausieren, Kontowechsel oder Beenden fest.
2. Wähle **Folien**, **Mail** oder **Aufgaben**. GhostCursor hat die Varianten lokal vorbereitet. **Dein Beitrag** ergänzt jede Datei, die du mit diesem Zusatz speicherst. Bei einer Präsentation kommt er auf eigene Folien, in Word in einen eigenen Abschnitt.
3. Optional kannst du bei einem passenden Einzeltext **Mit ChatGPT** oder die Schaltfläche deines Anbieters wählen. Das überträgt den festgehaltenen Ausgangstext und gegebenenfalls freigegebene Stilmerkmale an den Anbieter. Dein eigener Beitrag bleibt lokal. Während die Antwort entsteht, kannst du schreiben, andere Varianten prüfen oder die Anfrage mit **KI stoppen** abbrechen.
4. **Im Hintergrund** bringt dich zur laufenden Beobachtung zurück. Deine sonstigen Freigaben für Live-Vorschläge gelten dort weiter. Arbeite in einer anderen App weiter. Je nach Zielprogramm kann GhostCursor eine passende Variante vorauswählen. Die Schaltfläche oben zeigt den Stand. Klicke sie an, um zurückzukehren.
5. Prüfe **KI-Entwurf** oder die lokale Fassung und speichere die gewünschte Variante unter einem neuen Namen. GhostCursor überschreibt keine vorhandene Datei. Die Dateien lassen sich auch ohne laufendes Office erzeugen. Eine Mail ist ein Word-Entwurf. Es geht keine Nachricht raus.

<img src="Parallel.png" width="390" alt="Parallele Entwürfe und eigener Beitrag in der Windows-App">

![Bearbeitbare Kennzahlenfolie aus dem lokalen Export, in PowerPoint geöffnet](Parallel-Folie.png)

**Was gleichzeitig läuft** – Du kannst deine Anwendung mit Maus und Tastatur bedienen. Der parallele Auftrag rechnet auf einer Kopie und verwendet weder den Zeiger noch die Zwischenablage. Die Antwort erscheint als eigene Variante. Das gilt für die Parallel-Funktion. Die klassische Desktopsteuerung des Assistenten kann weiterhin Maus und Tastatur beanspruchen.

**Grenzen** – Du kannst bis zu vier Aufträge offen halten. Über alle Aufträge hinweg kann eine Modellanfrage gleichzeitig laufen. Während die große Ansicht offen ist, ruht die Beobachtung anderer Fensterinhalte. Speichere eigene Ergänzungen vor der Pause. Zweimal **Löschen** verwirft den gewählten Auftrag. Das normale Kurzzeitgedächtnis ohne Festhalten bleibt auf 45 Sekunden begrenzt.

**Zahlen** – Klicke nach einer stabilen Excel-Markierung auf **Parallel**. GhostCursor bereitet eine Word-Tabelle, eine Präsentation mit den Extremwerten je Datenreihe und eine Mail vor. Für ein natives Diagramm in einer offenen Präsentation nutze den normalen Wechsel zu PowerPoint. Tabellen, verbundene Quellen und Markierungen aus den zusätzlichen Apps bleiben im parallelen Arbeitsbereich lokal.

<img src="Assistent.png" width="300" alt="Einstellungen des Assistenten mit einem lokalen Testmodell">

## Aus einer Tabelle wird ein Diagramm

Markiere die folgenden drei Spalten einschließlich Kopfzeile in einem unterstützten Editor. Die Spalten sind durch Tabulatoren getrennt. Alternativ kann eine fertige Antwort des Assistenten eine vollständige Markdown-Tabelle enthalten. Aktiviere dafür **Antworten des Assistenten** im verbundenen Profil. Für die Erkennung muss die Antwort ausschließlich aus der Tabelle bestehen.

```text
Quartal	Umsatz	Plan
Q1	12,5	14
Q2	28	26
Q3	19	23
Q4	34	32
```

Wechsle zu PowerPoint. Wähle eine Darstellung und prüfe unter **Original** die Werte. **Einfügen** erzeugt ein bearbeitbares Diagramm oder eine Tabelle. In Word erscheint die Tabelle als erste Möglichkeit. **Kopieren** übernimmt den Ausgangstext. Die Vorschau unten zeigt das Beispiel ohne die Spalte Plan.

<img src="Tabellenantwort.png" width="344" alt="Ein lokaler Diagrammvorschlag aus einer Antwort des Assistenten">

GhostCursor braucht eine Spalte mit eindeutigen Bezeichnungen, eine bis fünf Zahlenreihen und zwei bis elf Datenzeilen. Zulässig sind ganze Zahlen oder bis zu zwei Nachkommastellen mit einheitlichem Dezimalzeichen. Prozentzeichen müssen bei allen Zahlen stehen oder bei keiner. Prüfe selbst, ob die Einheiten der Spalten zusammenpassen. Die Umwandlung erfolgt lokal. Eine schon erzeugte Antwort erfordert keine weitere KI-Anfrage.

## Aus einer Recherche wird eine Folienserie

1. Öffne eine bearbeitbare PowerPoint-Präsentation im Querformat. Aktiviere in GhostCursor die Vorschläge und markiere im Browser einen Text mit mindestens vier kurzen Sätzen.
2. Wechsle zur gewünschten Folie. Wähle **Folienserie** und scrolle durch die Vorschau. Die App wählt vollständige Aussagen aus. Lange Sätze über 175 Zeichen können entfallen. Prüfe deshalb, ob wichtige Einschränkungen enthalten sind.
3. Klicke **Folien einfügen**, um zwei bis fünf neue Folien hinter der aktuellen Folie zu ergänzen. Die Textfelder lassen sich anschließend in PowerPoint bearbeiten. **Kopieren** übernimmt die Gliederung als Text.

<img src="Folienserie.png" width="344" alt="Vorschau einer Serie mit zwei Folien">

Eine einzelne, klar bezifferte Prozentangabe kann die App hervorheben. Die Aussage bleibt zum Abgleich daneben stehen. Die neuen Folien verwenden einen weißen Hintergrund und im Stil Office die erste Akzentfarbe des Folienmasters. Die verwendeten Texte stammen aus der Markierung oder einer freigegebenen Assistentenantwort.

![Mit synthetischen Testdaten in PowerPoint erzeugte Folie](Kennzahl.png)

## Welche Informationen zusammengehören

Unter **Quellen und Gedächtnis → Gedächtnis** kannst du **Kontext verbinden** einschalten. Markiere für einen Test in zwei verschiedenen Browserfenstern jeweils zwei kurze Sätze mit denselben zwei aussagekräftigen Stichwörtern. Auch ein zweites Fenster derselben App kann jetzt eine eigene Quelle sein. In **Quellen** siehst du die verknüpfte Fassung. Bei einer passenden Folienserie bekommt jede Quelle eine eigene Seite. Eine neue Markierung im selben Fenster ersetzt die vorige.

Pro Quelle gelten 45 Sekunden ab der letzten Beobachtung. Die Frist läuft auch beim Durchblättern der Vorschau weiter. Das Verknüpfen überträgt die Ausschnitte nicht an den KI-Anbieter. Separat aktivierte automatische Anfragen können die aktuelle einzelne Markierung übertragen.

## Was vor dem nächsten Wechsel vorbereitet wird

Bestätigte und verworfene Vorschläge helfen der App, bis zu zwei wahrscheinliche Ziele vorzubereiten. Sie bezieht bei bekannten Abläufen die Zwischenstation ein. Bei gleich starkem ersten und zweiten Ziel zeigt sie keine bevorzugte App an. Die optionale Speicherung umfasst Kategorien und Zähler. Die Entwürfe bleiben im Arbeitsspeicher.

**Weitere Programme** und **Markierte Listeneinträge** unter **Datenquellen** schalten die zusätzliche Listenfunktion ein. Sie liest lokal die Namen von zwei bis acht ausgewählten Einträgen, wenn Windows die Auswahl im fokussierten Listenfeld bereitstellt. Eine einzelne automatisch hervorgehobene Zeile reicht nicht. Auch die Namen können private Inhalte enthalten. Beide Schalter lassen sich wieder ausschalten.

## Grenzen des aktuellen Tests

Die Office-Prüfung verwendet neue, temporäre Dokumente. Die Listenprüfung verwendet ein isoliertes Chromium-Fenster. Reale Apps können ihre Oberfläche anders an Windows melden. Die zusätzliche Erkennung wertet keine beliebigen Bildschirmpixel aus. Sie kann fertige Analysen des Assistenten weiterverarbeiten. Einzelne Meldungen und Einrichtungsseiten bleiben auf Englisch.
