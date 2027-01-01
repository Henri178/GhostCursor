# GhostCursor im Praxistest

## Windows-Vorschau 21 · Ticketbericht neben der Hallenliste

Im [Tourtest](Tests/FieldTour.cs) liegen zwei als Tabellen formatierte Listen im Zielblatt. Der erste Versuch mit einer Liste und dem [bisherigen Programmstand](https://github.com/Henri178/GhostCursor/commit/67233c2151faa100b4f3ca68c367d292b05fa8bc) zeigte fünf Abweichungen. Die Prüfung nahm drei einzelne Zellen am Listenrand an und wies zwei leere Bereiche mit Abstand ab. Der Test beendete diesen Durchlauf vor dem Schreiben.

Mit der neuen Prüfung und einer zweiten Liste bestanden alle 16 Prüfungen. Die Listen standen in **B3 bis D6** und **K3 bis L5**.

| Vorgang | Ergebnis |
| --- | --- |
| Die Teststeuerung ergänzt in Word „Wer klärt die Hallenbelegung?“ während der Excel-Übergabe. | Die zwölf Zellen in F3 bis H6 enthalten die Ticketzahlen mit Beschriftungen. Word bleibt vorn und die Auswahl in Excel auf A1. |
| In der Hallenliste ändert sich die Kapazität für Köln auf 950. | Die Änderung bleibt bestehen. Eine separat freigegebene Notiz landet in F8. |
| Während der letzten Fensterprüfung wächst die Liste erst bis Zeile 7 und im nächsten Fall bis Zeile 8. | Der erste Versuch lässt B8 bis D11 leer. Auch die einzelne Notiz für B9 wird abgewiesen. Beide Freigaben sind verbraucht. |
| Auf dem Blatt **Plan** steht in F11 „Eigenes Budget“. | Das Blatt bleibt aktiv. Nur **Tour** erhält den zweiten Bericht in F11 bis H14. |

Nach erneutem Öffnen wurden beide Listen, die Einträge in Excel und die Frage in Word kontrolliert. Die Teststeuerung nutzte eigene Dokumente und die Office-Schnittstellen. Sie prüft den Windows-Adapter. Ein Mensch am selben Desktop und eine Freigabe über die sichtbare Leiste waren in diesem Lauf nicht beteiligt. Eine nach dem letzten Lesezugriff eintreffende Eingabe kann weiterhin mit dem Schreiben zusammentreffen.

Der [Konflikttest](Tests/FieldText.cs) bestand 52 Prüfungen und der [Zwei-Fenster-Test](Tests/FieldWindows.cs) 41 Prüfungen in Excel, Word und PowerPoint. In einem getrennten Lauf mit der [sichtbaren Leiste](../scripts/ghost-slide-review.js) durchlief die Windows-Komponente aus dem Programmordner die Energieaufgabe mit 22 lokalen Befehlen und 55 bestandenen Prüfungen. Nach erneutem Öffnen stimmten die sechs Kategorien und zwölf Zahlen im PowerPoint-Diagramm. In der absichtlich belegten Zelle K52 blieb nur die eigene Notiz.

Die Ordnerfassung startete mit eigenem leerem Profil und deaktivierter Beobachtung. Die 88 Programmdateien wurden mit den geprüften Komponenten verglichen. Die Windows-Prüfsuite bestand 453 Prüfungen. Die Projektprüfung ergab 1.375 bestandene und drei übersprungene Tests. Der Electron-Test lief bis zum regulären Beenden. Die Angaben beziehen sich auf diesen Windows-Rechner. Erfahrungen mit einem Menschen am selben Desktop, ein realer Mikrofontest und ein frisch eingerichtetes Windows stehen noch aus.

Für den Tourtest müssen Word und Excel zunächst geschlossen sein. Die Testprogramme wie [unten beschrieben](#den-test-wiederholen) bauen und einen neuen Ordner verwenden.

```powershell
$ordner = Join-Path $env:TEMP ("GhostCursor-Tour-" + [guid]::NewGuid().ToString("N"))
& ./ghost/Tests/bin/Release/net10.0-windows/GhostChecks.exe --field-tour $ordner
```

## Windows-Vorschau 20 · Das Zielblatt bleibt vorgemerkt

Im [vorherigen Stand](https://github.com/Henri178/GhostCursor/commit/85c7ae04a28bef508a54854e9e8f1534af866c9b) brach die Übergabe in eine zweite Excel-Datei ab, wenn dort ein anderes Blatt aktiv war. In [Vorschau 20](https://github.com/Henri178/GhostCursor/commit/741c5a6e3aba58ba3fd4683a58ee4f7831c3241a) merkt sich GhostCursor bei der Freigabe zusätzlich das aktuell angezeigte Arbeitsblatt. Die Einfügestelle bleibt auf dem zuvor geprüften Blatt. GhostCursor wechselt dafür weder das Blatt noch die Auswahl.

### Programmübergreifende Aufgabe

Im [Praxistest mit der Leiste](Tests/FieldReview.cs) blieb Word vorne. In der Excel-Mappe war **Besprechung** aktiv und K43 ausgewählt. Dort stand „Budget noch offen“. Nach **Nebenbei in Excel** enthielt **Netzeinspeisung** in J41 bis L47 alle 21 Werte und Beschriftungen aus A5 bis C11. In **Besprechung** blieb im selben Bereich nur die eigene Notiz. [Nach dem erneuten Öffnen](Tests/FieldEnergy.cs) stimmten beide Arbeitsblätter.

Der Ablauf bestand 55 Prüfungen mit 22 lokalen Befehlen. Er umfasst auch den Word-Bericht, die Notiz „Bitte prüfen · Windkraft · Rückfragen“ sowie eine Folienserie im aktiven PowerPoint-Fenster und eine zweite Einfügung im Hintergrund. Für die drei Folien kam die Rückmeldung im aktiven Fenster nach rund 16 Sekunden und im Hintergrund nach rund 23 Sekunden. Das sind einzelne Messungen auf diesem Rechner.

### Eingaben während der Fensterprüfung

Im [Konflikttest](Tests/FieldText.cs) schlugen anfangs fünf neue Fälle fehl. Die Ziele waren weiterhin leer, obwohl sich ihre Verwendung geändert hatte. Die letzte Prüfung berücksichtigt nun auch folgende Änderungen.

| Änderung während der Prüfung | Ergebnis |
| --- | --- |
| Excel-Zeile 57 ausgeblendet | D57 blieb leer. |
| Datenregel in AB4 | Der ganze Bereich AA2 bis AB5 blieb leer. |
| Notiz in AE5 | AD2 bis AE5 blieb frei. |
| Textformat in AH4 | AG2 bis AH5 blieb frei. |
| Word-Kommentar vom vorherigen bis in den nächsten Absatz | Der leere Absatz und der Kommentar blieben erhalten. |

In neuen Testdateien bestanden alle 52 Prüfungen. Die Testbereiche für die ausgeblendete Zeile und eine große Tabelle wurden zuvor getrennt, weil sie sich in einem ersten Versuch überschnitten.

### Wiederholte Freigaben

Der [Zwei-Fenster-Test](Tests/FieldWindows.cs) bestand 41 Prüfungen in Excel, Word und PowerPoint. Der zusätzliche Excel-Lauf verwendet acht Runden mit je vier getrennten Freigaben. In jeder Runde erhält das Zielblatt eine Tabelle und einen Text. Eine zwischenzeitlich eingetragene Formel sperrt die dritte Einfügung. Ein Stopp lässt die vierte Stelle leer. Die Teststeuerung ergänzt währenddessen vier Einträge in der vorderen Mappe und kontrolliert nach dem Öffnen alle drei Arbeitsblätter.

Ein Versuch endete schon vor der ersten Übergabe, weil das Testfenster nicht aktiv war. Ein weiterer stoppte in Runde zwei bei der Zielprüfung. Die genaue Ursache ließ sich nicht belegen. Danach bestanden der Diagnose-Build, der reguläre Build und die Bibliothek aus dem Paket in drei getrennten Durchgängen jeweils alle 41 Prüfungen des Excel-Laufs. Die Fokusprüfung und die Zeitlimits blieben unverändert.

Für eine Wiederholung alle Office-Anwendungen schließen, auf einer freien Windows-Sitzung die [Testprogramme bauen](#den-test-wiederholen) und einen neuen Ordner verwenden.

```powershell
$ordner = Join-Path $env:TEMP ("GhostCursor-20-" + [guid]::NewGuid().ToString("N"))
& ./ghost/Tests/bin/Release/net10.0-windows/GhostChecks.exe --field-workload $ordner
```

### Das Windows-Paket prüfen

Bei einem lokalen Update zeigte npm für `ws` bereits 8.23.4 an. Das installierte Paket und das zuvor gebaute Archiv enthielten noch 8.23.2. Die [neue Prüfung](https://github.com/Henri178/GhostCursor/commit/5b99afbab938d92b44c034aded19785cc4bf306f) vergleicht den Namen und die Version jeder direkten Laufzeitabhängigkeit auf der Festplatte und im gepackten Archiv mit der Sperrdatei. Beide alten Kopien fielen durch. Nach einer frischen Installation enthielt das Archiv `ws` 8.23.4. Die 17 weiteren Dateien dieses Pakets stimmten byteweise mit der geprüften Installation überein.

Die Projektprüfung ergab 1.375 bestandene und drei übersprungene Tests. Der Electron-Test lief bis zum regulären Beenden. Die Windows-Komponente bestand 442 Prüfungen. Die Testgruppen überschneiden sich. Die Office-Läufe verwendeten die Windows-Komponente vor dem Update der WebSocket-Bibliothek. Alle vier Dateien dieser Komponente blieben beim erneuten Packen bytegleich. Die lokalen Whisper- und Llama-Dienste wurden per Prüfsumme übernommen.

Die Ordnerfassung startete mit leerem Profil und inaktiver Beobachtung. Die Windows-Leiste lief nach 1,6 Sekunden. Die Teststeuerung bestätigte die Startseite nach rund 30 Sekunden, einschließlich der Dateiprüfungen. Beide Prozesse beendeten sich regulär.

Beim Start der Einzeldatei in einem komprimierten Testverzeichnis lief nach 160 Sekunden die Wartezeit des Tests ab. Das Windows-Programm startete nach etwa 292 Sekunden. Zu diesem Zeitpunkt belegten das Archiv und zwei Programmverzeichnisse zusammen rund 1,1 GB vor Dateisystemkompression. Ein zweites Prüfprogramm kontrollierte dieselbe Instanz. Die Beobachtung war aus. Alle 88 Programmdateien stimmten mit der Ordnerfassung überein. Nach dem Beenden über die Leiste war das temporäre Programm entfernt. Das zweite Prüfprogramm konnte den Exitcode des bereits laufenden Starters nicht auslesen. Die Zeiten sind Einzelmessungen. Für diesen Rechner empfehle ich die Ordnerfassung.

Die Eingaben und Bestätigungen kamen aus Testprogrammen in eigenen Dateien. Acht Runden ersetzen keinen mehrstündigen Betrieb. Gemeinsames Arbeiten mit einer Person, Mikrofon, Outlook-Testkonto, ein frisch installiertes Windows und die Signatur stehen aus. Windows kann Fokuswechsel verspätet melden. Office liest und schreibt in getrennten Aufrufen. Eine Änderung nach der letzten Prüfung ist weiterhin möglich.

## Windows-Vorschau 19 · Eingaben während der letzten Prüfung

Beim [vorherigen Build](https://github.com/Henri178/GhostCursor/commit/835e9d4822b43640683214be9a156ed60f4dc308) konnte sich das Ziel während der letzten Fensterprüfung ändern. In drei gezielten Fällen fügte die Teststeuerung zu diesem Zeitpunkt über die Office-Schnittstelle eigenen Text ein. Alle drei Fälle schlugen zunächst fehl. Die übrigen 43 Prüfungen in diesem Ablauf bestanden.

Im [korrigierten Build](https://github.com/Henri178/GhostCursor/commit/5c180b929bfd8327aa0d5b84855ac6a607c91241) prüft GhostCursor die Belegung und die Auswahl nach der Fensterprüfung erneut. Vor dem Schreibaufruf vergleicht es das Vordergrundfenster und prüft auf Stopp, gemeldete Fokuswechsel und Fristablauf. Lesen und Schreiben sind getrennte Office-Aufrufe. Eine Änderung zwischen beiden bleibt möglich.

| Prüfung in neuen lokalen Dateien | Ergebnis |
| --- | --- |
| Einzelzelle C13 in Excel | „Meine Zahl“ blieb allein stehen. Eine erneute Freigabe mit derselben Vorschau war gesperrt. |
| Excel-Tabelle X2 bis Y5 bei aktivem Blatt „Wochenplan“ | Nur Y4 des Zielblatts enthielt „Eigene Zahl“. Die anderen sieben Zellen blieben leer. Der Cursor blieb auf Y4 im Arbeitsblatt „Wochenplan“. |
| Leerer Word-Absatz | Der Absatz enthielt ausschließlich „Mein Absatz“. |
| Stopp nach der letzten Freigabeprüfung | D13 blieb leer. Die verbrauchte Vorschau ließ sich nicht erneut bestätigen. |

Ein Durchgang endete vorzeitig, als Excel im Eingabemodus einen Aufruf ablehnte. Die Testmappe wurde separat gesichert. Mit neuen Dateien bestanden alle 47 [Word- und Excel-Prüfungen](Tests/FieldText.cs). Die vier zusätzlichen Prüfungen sind darin enthalten.

Der programmübergreifende [Office-Ablauf](Tests/FieldReview.cs) verwendete die Windows-Leiste aus dem Paket. Insgesamt bestanden 53 Prüfungen mit 22 lokalen Befehlen. In Excel blieb beim Konflikt nur „Meine Notiz“ in K52 stehen. Erst nach einer eigenen Freigabe für J41 bis L47 wurden alle 21 Werte und Beschriftungen übertragen. Der getrennt freigegebene Word-Bericht und die Schlussnotiz blieben beim erneuten Öffnen erhalten. In PowerPoint stimmten die Diagrammdaten und die redaktionelle Schlussfolie. Die neun Folien enthalten die Testserie zweimal, einmal im aktiven Fenster und einmal im Hintergrund eingefügt.

Beim [Test mit zwei Fenstern](Tests/FieldWindows.cs) bestanden 28 Prüfungen mit der Windows-Bibliothek aus dem Paket. In Word, Excel und PowerPoint konnte die Teststeuerung im ersten Dokument weiterschreiben, während das zweite die freigegebene Änderung erhielt. Zwei Ansichten derselben Datei blieben gesperrt. Ein kurzer Wechsel in die Zielmappe und zurück unterbrach die Freigabe und ließ den Bereich frei.

Die Windows-Bibliothek des Pakets bestand außerdem 442 Prüfungen. Die JavaScript-Prüfung ergab 1.373 bestandene und drei übersprungene Tests. Diese Zahlen werden getrennt ausgewiesen. Zwei Tests der Kommandozeile hingen unter Last vom Zeitpunkt eines simulierten Fokuswechsels ab. Die Teststeuerung simuliert die Rückkehr aus dem Terminal nun bei der nächsten Fensterabfrage. Die Fokusprüfung und das Zeitlimit der Anwendung blieben unverändert.

Die Ordnerfassung und die portable Einzeldatei starteten mit jeweils leerem Profil und ausgeschalteten Vorschlägen. Beide beendeten sich über die Windows-Leiste. Alle 88 Programmdateien im Archiv entsprachen dem Ordner-Build. Unter Last war die Startseite im Test nach rund 17 Sekunden aus dem Ordner und nach rund 91 Sekunden aus der Einzeldatei bereit. Die Zeitwerte schließen mehrere Dateiprüfungen ein. Der erste Electron-Test überschritt beim Start der Leiste das Zeitlimit. Ein separater Durchgang mit unverändertem Zeitlimit bestand bis zum regulären Beenden.

Die [Befehle für die Testläufe](#den-test-wiederholen) stehen im Abschnitt zu Vorschau 18. Die Eingaben und Bestätigungen kamen vom Testprogramm. Der Test mit einer Person, ein echtes Mikrofon, ein Outlook-Testkonto, längerer Betrieb und ein frisch eingerichtetes Windows stehen noch aus. Die lokale Vorschau ist unsigniert. Die vorhandenen Laufzeiten für Whisper und Llama wurden anhand ihrer Prüfsummen übernommen. Für einen vollständigen Neubau dieser Dienste fehlte CMake.

## Windows-Vorschau 18 · Das richtige Ziel wieder öffnen

Mit dem [Windows-Stand 835e9d4](https://github.com/Henri178/GhostCursor/commit/835e9d4822b43640683214be9a156ed60f4dc308) lässt sich ein vorgemerktes Ziel im aktuellen Auftrag oder in einem anderen Auftrag aufrufen. Die Leiste öffnet dafür eine Vorschau. Erst die zugehörige Schaltfläche gibt den Schreibvorgang frei. Die ursprüngliche Frist von zwei Minuten läuft weiter.

Vor der Korrektur konnte „Ghost, Auftrag zwei freigeben“ die einzige Vormerkung im ersten Auftrag löschen. Der lokale Befehl wurde abgewiesen, löste dabei aber denselben Abbruch wie eine ausdrückliche Stornierung aus. Der [Praxistest](Tests/FieldReview.cs) prüft nun, dass die Excel-Zelle G7 leer bleibt und die Vorschau weiterhin erreichbar ist. Eine aktive Vorschau oder eine laufende Einfügung kann durch einen abgewiesenen Befehl weiterhin gestoppt werden.

Der vollständige Durchgang mit der Windows-Leiste aus dem Paket bestand 53 Prüfungen. Die Teststeuerung übergab 22 lokale Befehle. Die folgenden Schritte liefen nacheinander mit jeweils eigener Vorschau und Bestätigung.

| Vordergrund | Aufgabe | Ergebnis nach erneutem Öffnen |
| --- | --- | --- |
| Word | Excel-Tabelle übertragen | Im zuerst gewählten Bereich J50 bis L56 blieb nur die zwischenzeitliche Notiz in K52. Nach einer neuen Freigabe enthielt J41 bis L47 alle 21 Werte und Beschriftungen aus A5 bis C11. |
| PowerPoint | Aus Auftrag 2 mit „Ghost, zeig mir das Word-Ziel von Auftrag eins“ zum Bericht wechseln | Der Absatz blieb bis zur Bestätigung leer. Danach standen der Bericht und die Schlussnotiz „Bitte prüfen · Windkraft · Rückfragen“ in der Datei. |
| Excel | Drei PowerPoint-Folien hinter Folie 2 einfügen | Zwei getrennt freigegebene Einfügungen derselben Serie ergaben insgesamt neun Folien. Die eigene redaktionelle Folie und die Daten des vorhandenen Diagramms blieben erhalten. |

Nachdem das Excel-Ziel verbraucht war, führte „Ghost, zeig mir das Excel-Ziel“ zur Meldung „Kein Excel-Ziel vorgemerkt“. Die verbleibende Folienposition ließ sich separat öffnen. Frühere Durchgänge endeten bei einem Fensterwechsel oder einer ausbleibenden Rückmeldung. Für drei PowerPoint-Folien betrug die Wartezeit im vollständigen Durchgang rund 12,0 Sekunden im aktiven Fenster und rund 10,1 Sekunden im Hintergrund. Damit lag schon die erste Rückmeldung an der alten Grenze von zwölf Sekunden. Die Teststeuerung wartet jetzt bei diesen Folien bis zu 45 Sekunden und bricht bei einer Stoppmeldung ab. Der Klick wird nicht wiederholt.

Mit der Windows-Bibliothek aus dem Paket bestand der [Test mit zwei Fenstern](Tests/FieldWindows.cs) 28 Prüfungen. Während der Einfügung in eine zweite Datei ergänzte die Teststeuerung die erste. In jeder der drei Anwendungen blieben Vordergrund und Zwischenablage erhalten. Eine zweite Ansicht derselben Datei war gesperrt. Ein kurzer Wechsel in die Excel-Zielmappe und zurück stoppte die Freigabe. Die Tabelle blieb leer.

Die [43 Prüfungen in Word und Excel](Tests/FieldText.cs) deckten auch zwei Arbeitsblätter mit derselben Zelladresse, eine neu gesetzte Eingaberegel, eine nachträgliche Formel und einen Stopp während der Kontrolle von 246 Zellen ab. Der Stopp ließ den gesamten Bereich leer. Im Word-Dokument blieben ein beweglicher Absatz, die Arbeitsposition und die zusätzlichen Eingaben erhalten.

Für den [Sprachtest](../scripts/ghost-slide-speech.js) las Microsoft Hedda Desktop 48 kurze Sätze in Dateien. Das lokale Whisper und die Befehlserkennung lieferten bei allen 48 die erwartete Aktion oder blieben bei Kontrollsätzen inaktiv. Einzelne Wörter wurden abweichend transkribiert. Geprüft wurde die Zuordnung des Befehls. Die Tests verwendeten weder ein Mikrofon noch einen externen Dienst.

Der Windows-Testlauf mit der Bibliothek aus dem Paket bestand 442 Prüfungen. Die Testgruppen überschneiden sich. Im JavaScript-Testlauf bestanden 1.373 Tests, drei wurden übersprungen. Ordnerfassung und portable EXE starteten mit jeweils leerem Testprofil und deaktivierten Vorschlägen. Beide beendeten sich über die Leiste. Alle 88 Programmdateien der entpackten EXE entsprachen dem Ordner-Build. Für die lokalen Whisper- und Llama-Dienste wurden geprüfte vorhandene Laufzeiten übernommen. Der vollständige Neubau der Dienste scheiterte auf diesem Rechner an fehlendem CMake.

### Den Test wiederholen

Für die [Vorbereitung](README.md) werden Windows x64, die Office-Desktopprogramme und für den Sprachtest die deutsche Desktopstimme benötigt. Schließe vor dem Office-Lauf offene Office-Dokumente und verwende einen freien Testdesktop. Die [Teststeuerung](../scripts/ghost-slide-review.js) legt eigene Dateien an und bedient nur die dazu gestartete Leiste. Für den letzten Befehl muss der [portable Build](README.md) mit Whisper bereits unter `dist/win-unpacked` vorliegen.

```powershell
dotnet build ghost/Tests/GhostChecks.csproj -c Release
npm.cmd run ghost:build
node scripts/ghost-slide-review.js --office-test
$testordner = Join-Path $env:TEMP ("GhostCursor-18-" + [guid]::NewGuid().ToString("N"))
& ./ghost/Tests/bin/Release/net10.0-windows/GhostChecks.exe --field-windows "$testordner-Fenster"
& ./ghost/Tests/bin/Release/net10.0-windows/GhostChecks.exe --field-text "$testordner-Text"
node scripts/ghost-slide-speech.js
```

Die Freigaben im Test kamen vom Testprogramm. Gemeinsames Arbeiten mit einer Person, Mikrofon und Outlook im Alltag, ein frisches Windows und ein mehrstündiger Betrieb stehen aus. Windows kann Fokuswechsel verspätet melden. Office prüft und schreibt in getrennten Schritten. Eine schon begonnene Änderung kann noch abschließen.

## Windows-Vorschau 17 · Drei Ziele für einen Auftrag

Im [geprüften Windows-Build](https://github.com/Henri178/GhostCursor/commit/f22d0583b8694cafed2297e0e6901a4209e46b55) bereitete GhostCursor aus sechs Excel-Datenzeilen einen Bericht, eine Tabelle und eine Folienserie vor. Die Teststeuerung bediente die Windows-Leiste mit neuen, lokal erzeugten Office-Dokumenten.

Vor der Änderung verschwand die PowerPoint-Vormerkung beim Prüfen des Excel-Ziels. Im neuen Durchgang ließ sich das Excel-Ziel einzeln verwerfen und neu festlegen. Nach dem Parken des Word-Absatzes waren alle drei Einfügestellen gleichzeitig verfügbar und noch unverändert. „Ghost, Ziel wieder anzeigen“ öffnete die Auswahl. Auch ein Wechsel zum zweiten Auftrag und zurück behielt alle drei Ziele.

| Vordergrund | Einzeln freigegebene Änderung | Ergebnis |
| --- | --- | --- |
| Word | Excel-Bereich J41 bis L47 | Alle 21 Werte und Beschriftungen entsprachen A5 bis C11. Die Word-Notiz ließ sich an der bisherigen Stelle ergänzen. |
| PowerPoint | Freier Absatz in Besprechung.docx | Der Bericht enthielt „Photovoltaik“. Die eigene Schlussnotiz blieb nach dem Speichern und Wiederöffnen erhalten. |
| Excel | Drei PowerPoint-Folien hinter Folie 2 | Der letzte Prüfschritt ergab insgesamt neun Folien. Die eigene redaktionelle Folie und die Daten des vorhandenen Diagramms blieben erhalten. |

In einem zweiten Durchgang trug die Teststeuerung nach dem Parken aller drei Ziele „Meine Notiz“ in K52 ein. Danach versuchte sie bei aktivem Word, die Tabelle im vorgemerkten Bereich J50 bis L56 freizugeben. GhostCursor hielt die gesamte Tabelle zurück und entfernte nur das Excel-Ziel. Der Word-Absatz und die Position in PowerPoint blieben vorgemerkt. Erst nach einer neuen Vorschau und Freigabe wurde J41 bis L47 befüllt. Beim Wiederöffnen stand die Notiz immer noch in K52. Die übrigen 20 Zellen des ersten Bereichs waren leer.

[FieldReview](Tests/FieldReview.cs) und [FieldEnergy](Tests/FieldEnergy.cs) bestanden mit dieser zusätzlichen Kollisionsprüfung alle 50 Prüfungen. Die drei erfolgreichen Einfügungen liefen nacheinander. Jede brauchte eine separate Freigabe. Die Bedienung war automatisiert.

Ein weiterer [Excel-Test](Tests/FieldWindows.cs) wechselte während der Übergabe kurz ins Zielfenster und sofort zurück. Die Prüfung des aktuellen Fensters allein hätte die Rückkehr akzeptiert. Die zusätzliche Ereignisprüfung stoppte den Auftrag. Der gesamte Bereich blieb leer. Erst eine neue Vorschau mit eigener Freigabe füllte die Tabelle. Windows kann Ereignisse verzögert zustellen und bereits laufende Office-Aufrufe können noch abschließen.

Für die Wiederholung auf einem Windows-Testrechner mit den drei Office-Desktopprogrammen zuerst das [Projekt vorbereiten](README.md) und alle offenen Office-Dokumente schließen. Die folgenden Befehle verwenden eigene Testdateien.

```powershell
dotnet build ghost/Tests/GhostChecks.csproj -c Release
npm.cmd run ghost:build
node scripts/ghost-slide-review.js --office-test
$testordner = Join-Path $env:TEMP ("GhostCursor-Fenster-" + [guid]::NewGuid().ToString("N"))
& ./ghost/Tests/bin/Release/net10.0-windows/GhostChecks.exe --field-windows $testordner
```

Der Fenstertest bestand alle 28 Prüfungen mit je zwei Dateien in Excel, Word und PowerPoint. Der kürzere Aufruf mit `--field-focus` prüft nur die zwölf Excel-Fälle. Für jeden Lauf einen neuen Ordnernamen wählen.

Die Windows-Prüfungen ergaben 440 bestandene Tests und weitere 67 Prüfungen der Leiste. Beim Start mit je einem leeren Testprofil war die Leiste über den entpackten Ordner nach 3,2 Sekunden und über die Einzeldatei nach 31,1 Sekunden bereit. Das sind Einzelmessungen. Die Beobachtung war aus. Alle 88 aus der EXE entpackten Programmdateien stimmten mit dem getesteten Ordner überein. Nach dem Beenden war das temporäre Programm entfernt.

Diese unsignierte Vorschau wurde auf einem Entwicklungsrechner getestet. Die gemeinsame Erprobung mit einer Person, ein Mikrofontest unter Alltagsbedingungen, ein echtes Mailkonto und ein frisches Windows-System stehen aus.

## Windows-Vorschau 16 · Zwei Dateien im selben Office-Programm

### Was während der Übergabe passiert

Der Lauf mit [FieldWindows](Tests/FieldWindows.cs) öffnete pro Programm zwei eigene Dateien in derselben Office-Instanz. Das Testprogramm änderte den Inhalt im vorderen Fenster während der Übergabe. Anschließend speicherte es beide Dateien, öffnete sie erneut und prüfte das Ergebnis.

| Vorderes Fenster | Freigegebenes Ziel im Hintergrund | Kontrolle |
| --- | --- | --- |
| Aufgaben.xlsx mit dem Eintrag „Lieferung klären“ | Wochenstand.xlsx, Tabelle in B3 bis D6 | Zellenauswahl F4 vorn und A9 im Ziel erhalten |
| Gespräch.docx mit der Ergänzung „am Dienstag“ | Wochenbericht.docx, Absatz zwischen Überschrift und Rückfragen | „um 10 Uhr“ schließt an derselben Schreibposition an |
| Agenda.pptx mit der Ergänzung „am Mittwoch“ | Wochenvergleich.pptx, Serie zwischen zwei bestehenden Folien | Markierung „Nächster“ und die ursprünglich angezeigte Zielfolie erhalten |

Alle 24 Prüfungen bestanden. Die Nummer der Windows-Zwischenablage blieb gleich. Die Fensterüberwachung registrierte keinen Fokuswechsel. Zwei Ansichten derselben Zieldatei sperrten die Freigabe in allen drei Programmen.

### Zwei Arbeitsblätter mit denselben Adressen

[FieldText](Tests/FieldText.cs) prüfte die Übergabe in U2 bis V5 und in W4 bei aktivem Wochenplan. Die eigenen Eingaben an den gleichen Adressen im Wochenplan blieben nach dem Wiederöffnen erhalten. Verstecken, Umbenennen oder Schützen des Zielblatts, gruppierte Blätter und die Rückkehr zum Ziel während der Übergabe verhinderten den Eintrag.

Zwei weitere Tests deckten Fehler auf. Ein spät gesetzter moderner Excel-Kommentar sperrte die einzelne Zelle zunächst nicht. Bei einer Tabelle mit 41 Zeilen und sechs Spalten fehlte die Abbruchprüfung im zweiten Durchgang. Nach der Korrektur blieben die kommentierte Zelle und beim Stopp alle 246 Tabellenzellen leer. Der Lauf bestand alle 43 Prüfungen einschließlich des Abbruchs während der Vorschau und unmittelbar vor der Einzelübergabe.

### Leiste und Programmwechsel

In der [Windows-Leiste](Tests/FieldReview.cs) prüfte der Test die aktive Schaltfläche beim Wechsel zwischen Zielblatt, zweitem Blatt, zweiter App und geparkter Präsentation. Alle 40 Prüfungen bestanden. In einem separaten Chromium-Fenster ohne Erweiterungen blieben acht Texteingaben und die Schreibposition erhalten, während Word, Excel und PowerPoint nacheinander ihre Ausgaben erhielten. Beim Lauf mit öffentlichen Quellen gelang der ausgewählte Belegblock genau einmal in Word. Excel blieb im Vordergrund.

Die Testeingaben und Freigaben erfolgten automatisiert. Ein Mensch am selben Desktop, ein echtes Mikrofon, ein Mailkonto, ein frisches Windows-System und eine signierte Ausgabe stehen noch aus. Excel und Word bieten zwischen letzter Prüfung und Änderung keine exklusive Sperre. Ein bereits begonnener Office-Aufruf kann auch nach einem Stopp noch abschließen.

## Windows-Vorschau 15 · Excel, PowerPoint und Word auf einem Desktop

### Schreiben bei aktivem Browser ohne Erweiterungen

In einer eigenen Chromium-Instanz mit deaktivierten Erweiterungen ergänzte der Test acht Textstücke im selben Feld. Währenddessen schrieb die Windows-Komponente einen überarbeiteten Word-Bericht, einen Status und zwölf Zellen in Excel und drei Folien in eine geöffnete Präsentation. Die Aufträge liefen nacheinander. Drei Eingaben im Browser erfolgten während des Folienaufbaus. Das Feld behielt den Fokus und die Schreibposition. Die Windows-Zwischenablage blieb unverändert. Nach dem Wiederöffnen stimmten alle drei Dateien einschließlich der eigenen Notiz und der inzwischen belegten Zelle.

### Einen Auftrag parken und weiterarbeiten

Der Lauf über die Windows-Oberfläche mit Excel und PowerPoint bestand 34 Prüfungen. Bei aktivem PowerPoint übernahm Excel den Bericht und die 21 Tabellenzellen der sechs Energieträger. Eine zweite, aus der Mailansicht angeforderte Bereichsvorschau blieb nach dem Verwerfen leer. Ein verschobenes Folienziel stoppte die Einfügung. Nach Wechsel und Rückkehr zum ersten Auftrag fügte PowerPoint die geparkte Serie bei aktivem Excel ein. Nach dem Wiederöffnen waren neun Folien, alle zwölf Diagrammwerte und der eigene redaktionelle Text vorhanden.

### Konflikte direkt vor der Übergabe

Eine einzelne ausgeblendete Zeile und ein gemischtes Zahlenformat führten zunächst zu Fehlern. Der neue Test prüft die Zahl der sichtbaren Zellen und das lokale Format. Nach dem Wiederöffnen blieben die Kennung 001, das Jahr als Text und Prozentzahlen einschließlich eines negativen Werts erhalten. Im separaten Konflikttest kamen direkt vor dem Schreiben eine Datenregel, eine Notiz, eine eigene Korrektur oder ein Formatwechsel hinzu. Jeder dieser Eingriffe stoppte den gesamten Bereich. Office bietet zwischen Prüfung und Schreiben weiterhin keine exklusive Sperre.

| Automatisierter Lauf | Bestandene Prüfungen |
| --- | ---: |
| Lokale Tests mit Vorschauen | 427 |
| Konflikte in Word und Excel | 28 |
| Arbeitsablauf mit Bericht, Kalenderdatei, Mailentwurf, Folien und vorgegebenen Fundstellen | 85 |
| PowerPoint im selben Fenster | 44 |
| Gestaltung, Kontrast, Werte und Abstände | 69 |
| Office mit Basistests | 462 |
| Beobachtung mit Basistests | 441 |
| Lokale Sprachbeispiele mit synthetischer Stimme | 36 |

Einige Läufe enthalten dieselben Basistests. Die Sprachprüfung umfasst den Tabellenbefehl, das als ein Wort erkannte „Zielparken“, das Wiederanzeigen und Kontrollsätze. Sie verwendet kein Mikrofon. Die Eingaben und Bestätigungen im Praxistest stammen von einem Testprogramm. Die persönliche Erprobung mit gleichzeitiger Handarbeit, ein frisches Windows-System, der Test mit einem echten Mailkonto und die Signatur stehen aus.

## Browser 0.4.1 · Einen langen Bericht bis zum Ende prüfen

Bei der Freigabe des Jahresvergleichs lag der letzte Abschnitt unterhalb des sichtbaren Ausschnitts. Der Test reproduzierte den fehlenden Hinweis mit einem langen Bericht. Im entpackten Add-on zeigt **Weiterlesen ↓** die nächste Passage mit einer Zeile Überlappung. Auf der letzten Seite bringt **Zum Anfang ↑** die erste Zeile zurück.

Der Test mit `--reading-only` erreichte bei 320, 360, 960 und 1.280 Pixeln Breite die letzte Zeile und kehrte jeweils an den Anfang zurück. Kein Schritt erteilte eine Freigabe. Bei der Kurzfassung verschwand die Lesehilfe. Beim Zurücksetzen stand das Original wieder am Anfang. Nach dem Abbruch waren Quelldatei und Ziel unverändert.

Der vollständige Lauf mit der entpackten ZIP bestand 117 Prüfungen in sichtbarem Chromium. Der Eintrag im Teambericht erfolgte nach 1.250 ms innerhalb von 2.303 ms im Arbeitstab. Bei aktivem Word erreichte der Text das mehrzeilige Feld nach 371 ms, den Nur-Text-Editor nach 430 ms und den formatierten Absatz nach 414 ms. Umgekehrt blieben im Browser bei Einträgen in Word und Excel vier Eingaben und die Schreibposition erhalten. Zwei getrennte Paketbauten ergaben dieselbe Browser-ZIP.

## Windows-Vorschau 14 und Browser 0.4.0 · 29. Dezember 2026

### Teambericht mit formatierten Absätzen

Im [lokalen Testformular](Tests/browser-demo.cjs) öffnete der Test per Klick die Lücke zwischen einem fett gesetzten Titel und einem kursiven Schlusssatz. Erst nach Bestätigung von **Absatz 2** durfte die Erweiterung den geprüften Bericht dort eintragen. Im Ziel entstand ein einzelner Textknoten. Leerzeichen, Zeilenumbrüche, Umlaute und als Text geschriebene HTML-Tags blieben erhalten. Die beiden Nachbarabsätze blieben dieselben Elemente. Der Prüftab erfuhr die Absatznummer und erhielt keinen Nachbartext.

| Eingabe im Vordergrund | Ziel im Hintergrund | Beobachtung mit der entpackten Erweiterung |
| --- | --- | --- |
| Drei Eingaben im anderen Tab | Leerzeile im Jahresvergleich | Einfügung nach 1.142 ms innerhalb von 2.174 ms |
| Drei Eingaben im anderen Tab | Absatz 2 im Teambericht | Einfügung nach 1.309 ms innerhalb von 2.343 ms |
| Sechs Änderungen in Word | Mehrzeiliges Feld, Nur-Text-Editor, Teambericht | Je ein Eintrag zwischen zwei Änderungen nach 411, 428 bzw. 431 ms |
| Vier Eingaben im Browser | Word und Excel | Bericht und Status nach erneutem Öffnen geprüft. Eine belegte Zelle blieb erhalten |

Die Eingaben kamen aus Testprogrammen. Eingabeposition und Fokus blieben beim Arbeiten erhalten. Die lokale Seite verzeichnete keine Übermittlung. Beim ersten Paketdurchlauf lief eine Prüfung der Dateiauswahl in ein Zeitlimit. Zweimal war der Prüftab vor der Freigabe verborgen. Die Klicks unterblieben. Nach verbesserter Testdiagnose bestanden alle fünf Durchläufe mit derselben ZIP. Die 112 Prüfungen in sichtbarem Chromium 159 bestanden auch mit dem Quellordner. Die Zeiten sind Einzelmessungen.

Eine Änderung am Ziel, am Nachbartext oder an der Schreibposition vor der Freigabe verhinderte den Eintrag. Änderte die Seite direkt beim `input` den Schlussabsatz, meldete die erste Fassung fälschlich Erfolg. Die korrigierte Fassung fordert zur Kontrolle auf und schreibt kein zweites Mal. Spätere Änderungen, automatisches Speichern und Weiterleiten durch die Webseite bleiben möglich.

Für den isolierten Test mit einem eigenen Chromium und einem freien Word verwende `node ghost/Tests/browser.cjs --visible --word --report`. Mit `--paragraphs-only` laufen die 19 Prüfungen für den Teambericht separat ohne Office-Oberfläche. Die [Testdatei](Tests/browser.cjs) verwendet den ausführbaren Chromium-Pfad aus `GHOST_CHROMIUM` und das zuvor in Release gebaute Projekt GhostChecks.

### Word-Notizen und unabhängige Aufträge

Die Auswertung von „von 9 bis 11 Uhr“ hatte bisher die Endzeit als Beginn verwendet. Für „eine Stunde“ war der Standardwert von 30 Minuten möglich. Der [Praxistest](Tests/FieldParallel.cs) speicherte ein Word-Dokument und las nach dem erneuten Öffnen drei Absätze einzeln über Word aus.

- Die erste Notiz erzeugte einen vorläufigen Termin von 9 bis 11 Uhr. Die zweite Notiz mit „14.15 Uhr für anderthalb Stunden“ ergab 14.15 bis 15.45 Uhr. Die dritte mit abweichender Dauer erzeugte keinen Vorschlag.
- Eine separate Auswertung der beiden Kalenderdateien prüfte die Ortszeiten aus den UTC-Werten, zwei verschiedene Kennungen und die fehlenden Teilnehmer. Der UTF-8-Mailentwurf enthielt weder Empfänger noch Anhänge. Der Dateidialog war kein Teil dieses Tests.
- Die lokale Variante bestand 62 Prüfungen. Die Variante mit der festen öffentlichen Suchanfrage „wind power Germany“ bestand 63. Drei Treffer aus Europe PMC wurden mit PubMed abgeglichen. Der laufende Abruf ersetzte die eigene Fassung nicht. Nach Freigabe enthielt Word genau einen Quellenblock und die eigene Schlussnotiz. Die Datenbanken verweisen jeweils auf dieselbe Veröffentlichung.
- Die Vergleichsfolie zeigte Nord +14, Süd −4 und West +3 MWh. Die Jahresfolien zeigten dieselben Ausgangs- und Endwerte wie die zugehörige Excel-Tabelle. Die separat aktualisierte Übungsdatei für den Browser verwendet für Nord 49 statt 44 MWh und damit +19 MWh.

Die [Outlook-Tests](Tests/CalendarChecks.cs) simulierten die COM-Schnittstelle mit lokal erzeugten Objekten. Ein bereits adressierter Entwurf erhielt vor der Korrektur Text, obwohl die Anzeige abgelehnt wurde. Jetzt werden Empfänger, Teilnehmer, Anhänge und bestehende Inhalte vor der ersten Änderung geprüft. Weitere Versuche betrafen einen Empfänger beim Formatwechsel, Abbruch und Rücklesen eines geänderten Inhalts. Ein echtes Outlook-Konto war nicht beteiligt.

Der Windows-Durchlauf bestand 407 Prüfungen. Mit Office waren es 442 und mit der zeitgesteuerten Leiste 421, jeweils einschließlich der gemeinsamen Prüfungen. Die Leiste übernahm die Akzentfarbe des Folienmasters und unterbrach einen laufenden Tabellenauftrag nach **Pause**.

### Prüfung der Paketdateien

- Die 88 Programmdateien im eingebetteten Archiv der portablen EXE stimmten per SHA-256 mit der Ordnerfassung überein. Das Windows-Modul aus dem Paket bestand 67 Prüfungen mit isolierten Testfenstern.
- Die lokale Spracherkennung ordnete alle 32 mit Microsoft Hedda erzeugten Sätze den erwarteten Aktionen oder dem Ausbleiben einer Aktion zu. Auch bei abweichenden Transkriptionen funktionierten die geprüften Befehle. Es wurde kein Mikrofon verwendet.
- In VS Code 1.151.1 bestand der aus der VSIX geladene Code alle 21 Prüfungen im separaten Profil. Bei vier offenen Dokumenten ließ sich nur die zweite Vormerkung verwerfen. Nach getrenntem Speichern ließen sich die Änderungen beider Testdateien wieder einlesen.

Die automatisierten Versuche ersetzen keinen gemeinsamen Test mit einer Person, einem realen Mikrofon oder einem frisch eingerichteten Windows-System.

## Windows-Vorschau 13 · Start aus der EXE und aus dem Ordner

Der Vergleich verwendete einen eigenen temporären Profilordner je Start, keine Zugangsdaten und Windows x64 mit der installierten .NET 10 Desktop Runtime 10.0.16. Alle 88 Programmdateien aus dem eingebetteten Archiv der portablen EXE stimmten per SHA-256 mit `dist/win-unpacked` überein. Das Archiv enthielt auch die vier geprüften Dateien des Windows-Moduls.

Gemessen wurde vom Prozessstart bis zur verfügbaren Schaltfläche **Vorschläge aktivieren**. Die Uhr lief während der Kontrolle der gestarteten Programmdateien weiter. Die Messwerte stammen von einem Rechner und sind keine Zeitgarantie.

| Reihenfolge | Begleitprozess erkannt | Startseite bereit |
| --- | ---: | ---: |
| Entpackter Ordner | 0,41 s | 3,52 s |
| Portable Einzeldatei | 21,71 s | 24,79 s |
| Entpackter Ordner, zweiter Start | 0,40 s | 3,23 s |
| Fertige Ordnerfassung am neuen Speicherort | 0,41 s | 3,49 s |

Das Testprogramm prüfte Prozesspfad und Startzeit, bevor es auf die eigene Leiste zugriff. Die Oberfläche zeigte **Quellen und Gedächtnis** und startete ohne aktive Beobachtung. Über **GhostCursor beenden** schlossen sich Windows-Leiste und Opensky regulär. Die Einzeldatei entfernte anschließend die temporär entpackte Anwendung. Die Ordnerfassung behielt die Programmdateien.

## Browser 0.3.1 · Wenn die Seite die Eingabe ablehnt

Im [lokalen Testformular](Tests/browser-demo.cjs) sperrte eine Eingaberegel den Bericht über `beforeinput`. Die frühere Erweiterung ließ diese Prüfung aus, schrieb den Bericht und meldete Erfolg. Der [Regressionstest](Tests/browser.cjs) reproduzierte den Fehler im Chromium-Testprofil.

Mit 0.3.1 liefen 92 Prüfungen im sichtbaren Chromium sowohl mit dem Quellordner als auch mit dem entpackten Add-on durch. Zwei unabhängige Paketbauten erzeugten dieselbe ZIP-Datei.

- Vor der Freigabe erhielt die Seite keinen Text. Bei einer erfolgreichen Freigabe kamen ein abbrechbares `beforeinput` vor der Änderung und genau ein `input` danach an. Eine Ablehnung funktionierte im leeren Feld, in der bestätigten Leerzeile und im Nur-Text-Editor.
- Eine zwischenzeitliche Schreibsperre, ein verschobener Cursor und eine Eingabe mit sofortigem Löschen verhinderten die Einfügung. Auch eine eigene Eingabe der Seite während der Prüfung blieb unverändert. GhostCursor wiederholte sie nicht.
- Die korrigierte Fassung erreichte die freigegebene Leerzeile nach 1.077 ms innerhalb einer Eingabefolge von 2.096 ms im Arbeitstab. Drei eigene Ergänzungen und die Schreibposition blieben erhalten. Beim Schreiben in Word traf der Hintergrundtext nach 420 ms im Textfeld und nach 416 ms im Nur-Text-Editor ein. Beide Einfügungen lagen zwischen zwei Word-Änderungen.

Die Seite kann den Text bereits bei der Prüfung lesen und weitergeben. Eine Ablehnung sagt nur aus, dass GhostCursor danach keinen eigenen Eintrag vornimmt. Die Versuche erfolgten mit Testdaten und gesteuerten Eingaben in separaten Prozessen.

## VS Code 0.4.0 · Mehrere offene Dokumente

Die gebaute VSIX wurde mit einem separaten Profil und einem eigenen Erweiterungsordner installiert. Die installierten Skripte und die Anleitung stimmten nach Vereinheitlichung der Zeilenenden mit dem Quellcode überein. Das Manifest enthielt zusätzlich die von VS Code erzeugten Installationsdaten. Der [Editor-Test](Tests/editor.cjs) lud die installierte Erweiterung und beendete alle 21 Prüfungen erfolgreich.

Vier offene Testdokumente hatten gleichzeitig eine vorgemerkte Zeile. Nach dem Abbruch des zweiten Eintrags blieben die anderen drei, der aktive Editor und seine Auswahl erhalten. Eine Änderung oberhalb der vorgemerkten Zeile während der Auswahl verschob das Ziel und sperrte die alte Auswahl. In zwei nebeneinander geöffneten Dateien wurden eigene Notizen und ein Bericht gleichzeitig ergänzt. Erst nach getrenntem Speichern durch den Test standen die Beiträge auf der Festplatte.

Die Dokumente und Editorgruppen liefen in VS Code. Die Antworten der beiden Auswahldialoge der Auftragsliste wurden im Test vorgegeben. Die [Dialogtests](../test/ghost-editor.test.js) prüfen sieben Abläufe einschließlich verspäteter Auswahl, Ordnerkonflikt und Ersetzen einer Vormerkung. Die manuelle Bedienung des Bestätigungsdialogs bleibt separat zu prüfen.

## Browser 0.3.0 · Einen vorhandenen Entwurf ergänzen

Zwei getrennte lokale Paketbauten haben dieselbe ZIP-Datei erzeugt. Der [Browsertest](Tests/browser.cjs) hat die entpackten Dateien mit den Quellen verglichen. 82 Prüfungen liefen mit einer lokalen Übungsseite im sichtbaren Chromium für Tests. Die Eingaben wurden über die Testverbindung dieses eigenen Browserprozesses ausgelöst.

- Vorhandene Einleitung und Schlussnotiz blieben im Zieltab. Im Prüftab erschienen die richtige Zeilennummer und die Feldbezeichnung. Eine Korrektur im Prüftab hob die Zeilenbestätigung auf. Erst nach erneuter Bestätigung wurde genau ein Text eingefügt.
- Beim Wechsel zum Arbeitstab traf die Korrektur nach 1.455 ms innerhalb eines Eingabeintervalls von 2.363 ms ein. Drei eigene Ergänzungen, Cursorposition und Vordergrund blieben bestehen. Die Quelldatei war bytegleich. Die Übungsseite erhielt keinen Formularversand.
- Nach einer Änderung des vorhandenen Texts, einer anderen Cursorposition oder einer zu geringen Gesamtlänge des Feldes blieb das Ziel unverändert. Kontrollen für geschützte Felder, Rückkehr zum Formular, Navigation, Ablauf und unklare Rückmeldungen blieben aktiv.
- In der Gegenrichtung blieben vier Eingaben im Browser erhalten, während Word und Excel die freigegebenen Beiträge aufnahmen. Bei aktiver Word-Bearbeitung kam die Eingabe im Hintergrund in beiden Feldtypen an. Der erste Start des Word-Tests für den Nur-Text-Editor überschritt die 25 Sekunden bis zur Bereitschaft, noch vor der Freigabe. Zwei getrennte Wiederholungen mit unveränderter Zeitgrenze liefen durch.

Die [Zustandstests](../test/ghost-browser-review.test.js) prüfen zusätzlich Abbruch, Auswahl und Bearbeitung mit kontrollierten Ereignissen. Die Messwerte stammen aus diesen lokalen Praxisläufen und sind keine Laufzeitgarantie für andere Rechner oder Webseiten.

## Vorschau 13 · Eingabe unmittelbar vor der Übernahme

[FieldText](Tests/FieldText.cs) erzeugt eine Prüfliste in Excel und einen Prüfplan in Word. Änderungen werden an festgelegten Stellen des laufenden Einfügevorgangs über die jeweilige Office-Schnittstelle ausgelöst. So lassen sich Konflikte ohne zeitlich abgestimmte Tastatureingaben wiederholen. Die 24 Prüfungen umfassen unter anderem folgende Fälle.

| Fall | Kontrolliertes Ergebnis |
| --- | --- |
| Excel | Eine von Hand ergänzte Notiz, eine Eingaberegel, eine Formel mit leerem Ergebnis und zuvor eingegebener Text bleiben geschützt. Beim Wechsel zurück in die vorgemerkte Zelle stoppt der Auftrag. Die freie Nachbarzelle erhält den Bericht. |
| Word | Ein Kommentar über mehrere Absätze, Textmarken, die Rückkehr des Cursors oder das Einschalten der Änderungsnachverfolgung verhindern die Einfügung. Ein separater Kommentar am Titel bleibt erhalten. |
| Erneutes Öffnen | Der Bericht steht zwischen dem geänderten Titel und den eigenen Notizen. In der Mappe bleiben Text, Formel, Eingaberegel und Beitrag an der vorgesehenen Stelle. |

Die Testdateien ersetzen keine Messung mit einem gleichzeitig schreibenden Menschen. Der letzte Lesezugriff und das Schreiben sind einzelne Office-Aufrufe.

## Vorschau 12 · Lernen und Projektwechsel

Die [Profilprüfung](Tests/ProfileChecks.cs) verwendet einen neuen temporären Ordner und die WPF-Bedienelemente der Anwendung. Zwei Sitzungen öffnen denselben Stand. Eine speichert neue Entscheidungen oder löscht die Datei. Die ältere Sitzung darf sie anschließend weder ersetzen noch wiederherstellen. Eine benachbarte Datei mit der Endung `.tmp` behält ihre ursprünglichen Bytes. Auch beschädigte Profile bleiben bei neuen Entscheidungen unberührt.

Die zweite Prüfung verbindet Browser, Word und Outlook mit dem Thema Recherche. In der Ansicht stehen genau eine angenommene und eine abgelehnte Mail. Abbrechen, ein Projektwechsel mit Rückkehr und eine Änderung zwischen Ansicht und Bestätigung sperren die Löschung. Nach erfolgreicher Löschung ist das Lernen aus und die gewählte Gestaltung noch vorhanden.

Der [Diagrammtest](Tests/Program.cs) bestätigt viermal eine Säule für dieselbe Zeitreihe. Ohne Freigabe bleibt die Linie an erster Stelle. Mit Freigabe wechselt der erste Vorschlag zur Säule.

## Browser 0.2.0 · Eingabe in einem zweiten Tab

Zwei getrennte lokale Paketbauten ergaben dieselbe ZIP-Datei. Der [Browsertest](Tests/browser.cjs) verglich die extrahierten Erweiterungsdateien mit dem Quellcode, lud sie in ein neues Profil von Chrome for Testing und verwendete ausschließlich die [lokale Übung](Tests/browser-demo.cjs). Die Eingaben wurden automatisiert. Die normale Browserinstallation und echte Konten blieben außen vor.

| Aufgabe | Ergebnis mit dem entpackten Paket |
| --- | --- |
| Zwei Arbeitsseiten und ein Prüftab | 72 Prüfungen im sichtbaren Browser. Nach ausdrücklicher Freigabe wurde ein lokaler Excel-Bericht in den inaktiven Projektvermerk eingefügt. Die Eingabe lag 1.155 ms nach der ersten und vor der letzten Änderung im Arbeitstab bei 2.198 ms. Drei eigene Eingaben, Textposition und Fokus blieben erhalten. Das Formular meldete ein Eingabeereignis und keinen Versand. |
| Wechsel zu Word | Mit einem normalen Textbereich und mit dem Nur-Text-Editor kam der Bericht zwischen zwei Word-Eingaben an. Gemessen wurden 360 von 1.698 ms und 382 von 1.696 ms. Das sind einzelne Beobachtungen. |
| Schreiben in Office bei aktivem Browser | Die vier Änderungen im Browser blieben samt Textposition erhalten. Word-Bericht und Excel-Status waren nach dem Öffnen korrekt. Die bereits belegte Zelle wurde übersprungen. |
| Unklare Ziele | Der Test änderte unter anderem die Beschriftung kurzzeitig, ersetzte das Element, belegte das Feld, wechselte den Editormodus und lud den Arbeitstab neu. Alle diese Fälle sperrten die Eingabe. Wurde der Text nach dem Einfügen von der Seite geändert, verlangte GhostCursor eine Sichtprüfung. |

Der [zusätzliche Zustandstest](../test/ghost-browser-review.test.js) simuliert unter anderem einen sehr kurzen Fokusverlust während der zweiten Dateiprüfung, eine verspätete Antwort und eine fehlende Bestätigung. Der Fokusverlust ließ die direkte Einfügung vor der Korrektur noch zu. Jetzt verwirft er die Freigabe.

Zum Wiederholen die [Voraussetzungen und Testdatei](#ablauf-wiederholen) vorbereiten. Setze `GHOST_BROWSER_DIR` auf die entpackte Erweiterung. Führe die Tests einzeln in einer freien Testsitzung aus. Ein fremdes Formular kann Eingaben sofort speichern, ändern oder versenden.

```powershell
node --test test/ghost-browser.test.js test/ghost-browser-review.test.js
node ghost/Tests/browser.cjs --visible
node ghost/Tests/browser.cjs --visible --word
node ghost/Tests/browser.cjs --visible --word --plain
$work = Join-Path ([IO.Path]::GetTempPath()) ("Testpark-" + [guid]::NewGuid().ToString("N"))
node ghost/Tests/browser.cjs --visible --office $work
```

## Vorschau 11 · Von der Excel-Auswahl zum Bericht mit Quellen

Der [Integrationstest](Tests/FieldParallel.cs) verwendet eine eigene Excel-Mappe mit drei Standorten, einen Word-Bericht und eine PowerPoint-Vorlage. Während ein zweiter Testzugriff in Excel schreibt, wird ein freier Absatz in Word ergänzt. Nach dem Wechsel des PowerPoint-Ziels kommen die Folien hinter Folie 2. Anschließend wählt der Test die Fundstellen aus und prüft das Textziel in Word. Der vorab bearbeitete Bericht bleibt erhalten.

| Lauf | Geprüftes Ergebnis |
| --- | --- |
| `--field-workspace` | 57 Prüfungen mit ausdrücklich gekennzeichneten Testdaten. Kein Internetabruf. |
| `--field-parallel` | 58 Prüfungen einschließlich der Suche nach **wind power Germany** und des Abgleichs mit PubMed. Die Recherche wird unabhängig gestartet. Das Schreiben des Quellenblocks bei aktivem Excel änderte den Vordergrund nicht. Nach erneutem Öffnen entsprach der gesamte Word-Text der erwarteten Fassung mit einer zusätzlichen eigenen Notiz und genau einem Quellenblock. |
| [Ausfall und Abbruch](Tests/LiteratureChecks.cs) | Simulierte HTTP-Fehler, Wartefrist, Umleitung, Zeitüberschreitung und Stopp zwischen zwei Abrufen. Ein im Original zurückgewiesener Satzteil genügte früher als Treffer. Jetzt muss ein ganzer Satz in beiden Abstracts vorkommen. |
| [Windows-Leiste](Tests/Program.cs) | 318 lokale Prüfungen, 332 im Lauf mit `--office --timer` einschließlich der lokalen Prüfungen. Die Leiste lässt sich nach dem Wechsel auf einen separaten Office-Thread zeichnen und während der Eingabe pausieren. |

Ein früherer Lauf bestand alle 54 Inhaltsprüfungen, doch die Excel-Testinstanz stürzte beim Beenden ab. Die [Testumgebung](Tests/OfficeFixture.cs) überwacht jetzt auch die Prozesshandles der selbst gestarteten Apps. Sie gibt die Office-Objekte auf dem Erzeugerthread frei und prüft die Exitcodes nach dessen Ende. In den beiden oben genannten Berichtsabläufen schlossen Excel, Word und PowerPoint regulär. In einem früheren Folienlauf stoppte die Änderungsprüfung beim zweiten Vorlagenbeispiel. Bei der Wiederholung bestanden alle 69 Prüfungen. Die genaue Ursache dieses einzelnen Stopps blieb offen.

Die Versuche verwenden automatisierte zweite Eingaben. Siehe [Testbefehle und Voraussetzungen](ADAPTER.md#lokal-prüfen).

## Vorschau 10 · Bearbeiten, unterbrechen und nach dem Öffnen nachmessen

Die folgenden Tests verwenden eigene Dateien unter Windows mit lokalem Desktop-Office. Der zweite Zugriff ist automatisiert. Ein gemeinsam mit einem Menschen bedienter Rechner und andere Office-Versionen bleiben offen.

| Aufgabe | Beobachtung |
| --- | --- |
| [Eine Tabelle einfügen](Tests/FieldTables.cs) | Neun Fälle und 18 Prüfungen. Die alte Word-Einfügung konnte eine neu markierte Passage ersetzen. Das feste Dokumentende und die Prüfung jeder Zelle schützen jetzt die Eingabe im Test. Bei einem Konflikt in Word oder PowerPoint blieb die belegte Zelle nach dem Öffnen erhalten. Die nächste blieb leer. |
| [Eine Serie abbrechen](Tests/FieldSlides.cs) | Die ursprüngliche Prüfung übersah Text in einer Grafik, Alternativtext und Vortragsnotizen. Alle drei Eingriffe blieben im Wiederholungstest erhalten. Eine unberührte Ergänzung wurde entfernt. Die Prüfung umfasst die automatisch eingetragene Foliennummer auf der Notizseite. |
| [Eine leere Präsentation um ein Liniendiagramm ergänzen](Tests/FieldChart.cs) | Zuerst enthielt die Arbeitsmappe 13, 27, 21 und 33. PowerPoint meldete null Datenpunkte und wechselte einmal das Fenster. Der Import einer vorbereiteten Folie bestand alle 16 Prüfungen. Das Original blieb leer. Die vier Werte, Kategorien, Linienfarbe und Beschriftungen waren vor und nach dem Öffnen korrekt. Kein Fokuswechsel und keine Änderung der Zwischenablage. |
| [Eine Folienserie im Zielformat öffnen](Tests/FieldPlots.cs) | 15 gerenderte Folien und 69 Prüfungen. Drei separat gespeicherte Serien in 16:9 und zwei Serien in einer dunklen 4:3-Vorlage. Geprüft wurden Werte, Nulllinie, Richtung, Breite, Kontrast, Ränder und Textgröße. Der Test misst die tatsächlich sichtbaren Zeichen. PowerPoint berücksichtigt beim gesamten Absatz auch die unsichtbare Absatzmarke. |
| [Die Leiste während des Schreibens pausieren](Tests/Program.cs) | Der Klick auf Pause direkt nach der Freigabe wurde früher übergangen. Im wiederholten WPF-Test wechselte die Leiste in den pausierten Zustand und die letzte Zelle blieb leer. |

Der kombinierte [Paralleltest](Tests/FieldParallel.cs) startete zusätzlich die öffentliche Suche nach `wind power Germany`. Ein Durchlauf bestand alle 54 Prüfungen. In weiteren Läufen bestanden die 53 lokalen Prüfungen, während der externe Abruf unter anderem mit HTTP 500, HTTP 503 oder Zeitüberschreitung endete. Diese Läufe gelten insgesamt als fehlgeschlagen. Die Office-Prüfung liest das Ergebnis der unabhängig laufenden Recherche erst zum Schluss, damit ein Netzausfall die übrigen Ergebnisse nicht verdeckt.

Zum Wiederholen die Prüfdatei mit `dotnet build ghost/Tests/GhostChecks.csproj -c Release` erzeugen. In einer freien Testsitzung ohne geöffnete Office-Apps jeweils einen **neuen lokalen Ordner** für die Ausgabe angeben. Die folgenden vier Läufe verwenden keine Recherche.

```powershell
$checks = ".\ghost\Tests\bin\Release\net10.0-windows\GhostChecks.exe"
foreach ($test in "tables","slides","chart","plots") {
  $dir = Join-Path $env:TEMP ("GhostCursor-" + [guid]::NewGuid().ToString("N"))
  & $checks "--field-$test" $dir
  if ($LASTEXITCODE -ne 0) { throw "Prüfung fehlgeschlagen · $test" }
  Write-Output $dir
}
```

## Vorschau 9 · Browser im Vordergrund und getrennte Korrekturen

Der [Office-Test mit aktivem Browser](Tests/BrowserOffice.cs) verwendete eigene Word- und Excel-Instanzen. Der zweite Prozess ergänzte die Notiz der lokalen Übungsseite in vier Schritten. Währenddessen schrieb GhostCursor den bearbeiteten Bericht in einen leeren Absatz und den Status in F3. F4 war inzwischen belegt und blieb unverändert. Der Test kontrollierte Fensterereignisse, Text, Schreibposition, Zwischenablage und die zwei wieder geöffneten Office-Dateien. Er prüfte außerdem, dass der Browser während der Einfügungen weder den Fokus verlor noch eine Formularübermittlung auslöste.

Der [Office-Lauf](Tests/FieldParallel.cs) prüfte die umgekehrte Kombination mit Excel im Vordergrund. Die Bearbeitung der lokalen Mail blieb vom Bericht getrennt. Der Test dekodierte den empfängerlosen EML-Entwurf, öffnete die Office-Ausgaben wieder und prüfte die drei gerenderten Folien. 51 Prüfungen bestanden. Die [Windows-Oberfläche](../scripts/ghost-window.js) bestand 67 Prüfungen mit isoliertem Profil und lokaler Testantwort, einschließlich des Vergleichs einer bearbeiteten Mail und des direkten Wechsels zu einer Ausgabe nach Auftragsnummer.

Im [Sprachtest](../scripts/ghost-slide-speech.js) mit Microsoft Hedda und dem lokal verpackten Whisper-Modell wurden 24 von 24 Befehlen richtig zugeordnet. Acht gewöhnliche Sätze lösten keine Auftrags- oder Zielaktion aus. Die Tests verwendeten weder ein Mikrofon noch eine echte Modellanfrage. Das Ergebnis gilt für diese Teststimme. Die Prüfung mit einer Person, weiteren Stimmen und anderen Office-Versionen bleibt offen.

Für den zusätzlich geprüften Ablauf mit dem Browser vorn ersetze nach dem unten beschriebenen Build den Aufruf mit `--word` durch `node ghost/Tests/browser.cjs --visible --office ../work/field/neuer-testordner`. Wähle einen noch nicht vorhandenen Ordner. Der Test öffnet die Anwendungen sichtbar. Die Eingaben gehen ausschließlich über die private Pipe an die lokale Testseite oder an die eigenen Office-Testdokumente.

## Vorschau 8 · Excel-Bericht im Browser, Notizen in Word

Der [Quelltest](Tests/FieldSource.cs) öffnete unter Windows eigene Office-Dokumente. In der Excel-Tabelle **Testpark** änderte er den Jahreswert für Nord von 44 auf 49 MWh. Die Vorschau am gleichen freien Word-Absatz verschwand. Die erneute Auswahl ergab **+19,0 MWh** statt **+14,0 MWh**. Süd blieb bei **−4,0 MWh**. Die Auswahl der separaten Notiz sperrte die alte Freigabe. Der Test las den neuen Bericht nach dem Export wieder ein. Alle zwölf Prüfungen bestanden.

Mit der separat gebauten Browser-Erweiterung 0.1.0 und Chrome for Testing 159 öffnete der [Browsertest](Tests/browser.cjs) eine lokale Übungsseite. Er lud genau diesen Bericht und wählte das erste der zwei Textfelder. Im sichtbaren Browser bestanden 33 Prüfungen, darunter Rückkehr zum Formular, Abbruch, Dateiaustausch, ein zeitversetztes Zurücksetzen durch die Webseite und der Austausch eines Elements mit gleicher ID. Ein Skriptklick im Prüftab genügte nicht zur Freigabe.

Für den Fensterwechsel schrieb ein [zweiter Testprozess](Tests/BrowserWord.cs) in sechs Schritten einen Satz in ein neues Word-Dokument. In einem Lauf kam das Eingabeereignis im inaktiven Formular 401 Millisekunden nach dem ersten abgeschlossenen Schritt und vor dem letzten Schritt bei 1.682 Millisekunden an. Word blieb bei den Kontrollen vorn. Die Übungsseite meldete genau eine Eingabe, keinen Fokuswechsel zurück zum Formular und keinen Versand. Der Bericht stimmte vollständig, die Notiz „Rückfrage“ blieb unangetastet.

Der Test verwendet automatisierte Änderungen in echtem Word. Er belegt weder eine manuelle Eingabe durch einen Menschen noch das Verhalten fremder Webseiten, anderer Browser oder anderer Office-Versionen. Die Webseite kann Eingaben später selbst ändern oder versenden.

### Ablauf wiederholen

Unter Windows mit Desktop-Office, .NET 10 SDK, Node.js 24 und einer lokalen Kopie von Chrome for Testing mit Unterstützung für `Extensions.triggerAction`. Verwende eine eigene Testsitzung ohne geöffnetes Word. Die beiden sichtbaren Schritte wechseln zwischen den eigenen Testfenstern. Eine neue lokale Ablage und ein neues Browserprofil sind Teil des Tests.

```powershell
dotnet build ghost/Tests/GhostChecks.csproj -c Release
$checks = (Resolve-Path ghost/Tests/bin/Release/net10.0-windows/GhostChecks.exe).Path
$sample = Join-Path ([IO.Path]::GetTempPath()) ("Testpark-" + [guid]::NewGuid().ToString("N"))
& $checks --field-source $sample
if ($LASTEXITCODE -ne 0) { throw "Excel-Prüfung fehlgeschlagen" }
$env:GHOST_OFFICE_SAMPLE = Join-Path $sample "GhostCursor - Bericht.txt"
$env:GHOST_CHROMIUM = (Resolve-Path 'C:/Test/Chrome/chrome.exe').Path
node ghost/Tests/browser.cjs
node ghost/Tests/browser.cjs --visible --word
```

Passe den Beispielpfad zu Chrome for Testing an. Ohne `GHOST_OFFICE_SAMPLE` erzeugt der Test einen kurzen eigenen Export. Mit `GHOST_BROWSER_DIR` lässt sich der entpackte Ordner aus dem [Paketbau](ADAPTER.md#erweiterungen-lokal-bauen) prüfen. Vor dem Start vergleicht der Test die enthaltenen Programmdateien mit dem lokalen Quellstand. Er verwendet ausschließlich den eigenen Browser über eine private Pipe. Der Übungsserver lauscht nur auf der lokalen Loopback-Adresse.

## VS Code mit zwei sichtbaren Editoren und Erweiterung 0.3.0

Im getrennten Testprofil von VS Code 1.150.0 unter Windows bestanden 19 Prüfungen mit der installierten Erweiterung. Der [Test](Tests/editor.cjs) schickte gleichzeitig eine Ergänzung an die aktiven Notizen und den freigegebenen Bericht an die zweite sichtbare Datei. Die Notizen blieben aktiv. Auf der Festplatte waren beide Originale unverändert, bis der Test die zwei Dokumente gesondert speicherte. Nach dem Schließen wurden beide Texte erneut gelesen.

In einem weiteren Versuch blieb eine Auswahl im aktiven Dokument erhalten. Ein Wechsel zum Ziel und zurück, das Verdecken der Zielansicht, eine eigene Eingabe in die Zielzeile oder ein ausgetauschter Export verhinderten jeweils die Einfügung. Die Tests rufen die Übergabe im Erweiterungshost direkt auf. Das Prüfen und Bestätigen des Dialogs durch eine Person bleibt offen.

## Kombinierter Test von Chromium und Assistent

Der bisherige Test verlor vor dem Aktivieren der Vorschläge den Fokus. Der [neue Testtreiber](Tests/WindowFixture.cs) deaktiviert die automatische Fokusübernahme durch UI Automation. Er prüft die Fensterzuordnung und beendet den Versuch, wenn das Testfenster nicht mehr vorn ist. Der Aufruf `node scripts/start.js scripts/ghost-window.js --selection` bestand in zwei Durchläufen je 58 Prüfungen. Darunter waren die Textauswahl in Chromium, der Schutz vor Überschreiben und der Wechsel zwischen eigenem Text und einem parallel erzeugten Testentwurf. Die Modellantwort stammt aus dem Testprogramm.

## Vorschau 7 · Zwei Programme auf demselben Desktop

Der [Test über die Bedienoberfläche](Tests/FieldReview.cs) erstellte zwei Aufträge für einen Jahresvergleich. Nach dem Wechsel zum zweiten Auftrag wurde das geparkte Ziel des ersten wieder angezeigt. Bei aktiver PowerPoint-Präsentation ergänzte die gesonderte Schaltfläche den Bericht in Excel. Der Windows-Fokusmonitor registrierte dabei keinen Wechsel. Eine vorher absichtlich belegte Zelle behielt ihren Inhalt. Das erneute Öffnen der Präsentation bestätigte beide Datenreihen und die eingefügten Folien. Alle 30 Prüfungen bestanden.

Im [Word- und Excel-Versuch](Tests/FieldParallel.cs) ergänzte ein Office-Thread einen freien Absatz in Word. Ein zweiter Thread bearbeitete gleichzeitig fünf Zellen einer eigenen Excel-Instanz. Die Eingaben und die Textposition in Word blieben erhalten. Der Versuch enthält außerdem die Prüfung einer Maildatei ohne Empfänger, eine ausdrücklich gestartete Suche nach „wind power Germany“ und die Kontrolle einer Präsentation mit dunklem Master. Beim Prüfen der Suchergebnisse werden Titel und Ausschnitte mit der PubMed-Fassung derselben Publikation verglichen.

Bei einem weiteren [PowerPoint-Test](Tests/FieldSlides.cs) änderte der zweite Zugriff ausschließlich die Position eines Titels. Vor der Korrektur entfernte der Abbruch diese Folie. Nach der Korrektur blieb die Änderung erhalten. Alle 41 Prüfungen bestanden. Das Verfahren prüft ausgewählte Merkmale der Formen. Änderungen an Animationen, Kommentaren oder einzelnen Zeichenformaten können unentdeckt bleiben.

Im [lokalen Edge-Formular](Tests/FieldEdge.cs) blieben das zweite Textfeld und die Zwischenablage unverändert. Die in einem isolierten VS-Code-Profil installierte Erweiterung 0.2.0 bestand elf Prüfungen einschließlich zweier offener Dokumente und des Tabwechsels während der Vorschau.

Die Testtreiber arbeiten mit eigens angelegten Dateien. Die Freigaben stammen aus dem Testablauf. Die Prüfungen ersetzen weder den Versuch mit einer Person am Desktop noch Tests mit einem echten Postfach oder wechselnden Webanwendungen.

## VS Code · Übergabe in eine vorgemerkte Zeile

Die optionale Erweiterung 0.1.0 wurde in einem isolierten Profil von VS Code 1.150.0 unter Windows installiert. Der [Integrationstest](Tests/editor.cjs) lud den installierten Code im Erweiterungshost und prüfte die drei Befehle. Der Windows-Testtreiber erzeugte mit dem normalen Editor-Adapter einen neuen Bericht im temporären Übergabeordner. Die leere Zielzeile wanderte beim Einfügen einer Überschrift mit. Die Einfügung erhielt den eigenen Text und die Cursorposition.

Alle neun Prüfschritte bestanden. Dazu gehörten eine belegte oder aktive Zielzeile, ein veränderter Bericht, ein Dokumentwechsel, eine Änderung während der Vorschau, der Ablauf der Vormerkung und der Abbruch. Die Testdateien enthielten Beispieldaten. Der Test rief die Logik hinter der Bestätigung direkt auf. Eine Person am Bestätigungsdialog und andere Betriebssysteme stehen aus.

## Vorschau 6 · Parallele Aufträge am Windows-Desktop

**Word, Excel und PowerPoint.** Die 36 Prüfungen in [FieldParallel](Tests/FieldParallel.cs) verwenden drei fiktive Standorte. Der Test erfasste eine echte Excel-Tabelle, erstellte einen Bericht und startete die öffentliche Suche nach *wind power Germany*. Eine nachträglich belegte Zelle, eine Formel mit leerem Ergebnis, der aktive Bereich, ein anderes Blatt, gruppierte Arbeitsblätter, eine versteckte Zeile und Blattschutz blockierten die Einfügung. In Word verschob eine Ergänzung weiter oben den reservierten Absatz. Vor und nach der Freigabe wurde im Folgeabsatz am selben Cursor geschrieben. Nach dem Wiederöffnen stimmten Textreihenfolge, Excel-Inhalte, Folienposition, Masterschrift und die neun Textblöcke der Serie.

**Über die Oberfläche.** In [FieldReview](Tests/FieldReview.cs) blieb Excel beim Konflikt und bei der erfolgreichen Einfügung aktiv. Das zweite Ziel kam über den lokalen Befehlskanal. Zwei festgehaltene Auswahlen blieben getrennt erreichbar. Beim Wechsel zu PowerPoint ließ sich das Folienziel korrigieren. Alle 28 Prüfungen einschließlich Diagramm und erneutem Öffnen bestanden. In einem getrennten Lauf mit zwei Zugriffen auf dieselbe Präsentation kamen alle elf Texteingaben während der Einfügung an. Alle 40 Prüfungen bestanden.

**Lokale Sprache.** Im letzten Lauf mit Microsoft Hedda und lokalem Whisper wurden je vier Folienbefehle mit „Ghost“ und „Ghost Cursor“ sowie vier Text- und Abbruchbefehle zugeordnet. Vier Kontrollsätze lösten keine Einfügevorschau aus. Die Auswertung berücksichtigt einzelne beobachtete Transkriptionsfehler nur in begrenzten Befehlsformen. Die Stichprobe stammt von einer synthetischen Stimme. Mikrofon und andere Stimmen sind offen.

**Reproduzierbarkeit.** Die Office-Tests brauchen den Vordergrund. Bei einem Wechsel des aktiven Fensters können sie vorzeitig stoppen. Warte vor dem nächsten Durchlauf, bis die eigene Testinstanz beendet ist. Die Tests verwenden lokale Automatisierung. Ein gleichzeitiger Versuch mit einer Person, Cloud-Koautorenschaft, weitere Office-Versionen und der neue Outlook-Weg an einem echten Konto stehen aus. Der Chromium-Test verwendet ein temporäres Electron-Fenster und eine simulierte Modellantwort.

## Vorschau 5 · Ziel vormerken und weiterarbeiten

**Vom Excel-Bereich zur Präsentation.** Der Test öffnete eine eigene Arbeitsmappe mit sechs Energieträgern und zwei Jahreswerten je Zeile. Er hielt A5:C11 über die GhostCursor-Oberfläche fest. Die erste Vorschau hinter Folie 1 wurde verworfen, die zweite von Folie 1 auf 2 umgelenkt. Bis dahin blieben alle drei Ausgangsfolien unverändert. Während auf der ursprünglichen dritten Folie Text markiert war, bestätigte der Test die drei neuen Folien. Die markierte Stelle blieb aktiv. Das Verschieben der Zielfolie vor einer weiteren Bestätigung blockierte die Einfügung. Alle 23 Prüfungen einschließlich Wiederöffnen bestanden.

**Gleichzeitige Bearbeitung.** In einem zweiten Durchlauf mit 20 Ausgangsfolien hielten zwei unabhängige Automatisierungszugriffe dieselbe Präsentation geöffnet. Während GhostCursor fünf Folien ergänzte, bearbeitete der zweite Zugriff die ursprüngliche Folie 17 in elf Schritten. Der vollständige Text blieb in der richtigen Reihenfolge erhalten. Geprüft wurden auch der Wechsel zu einer anderen Folie vor der Freigabe, der Abbruch und die Übernahme einer neuen Folie. Alle 40 Prüfungen bestanden.

**Was gemessen wurde.** Beim ersten Oberflächentest verlor PowerPoint den Fokus. Die Prüfschaltflächen lassen den Editor jetzt aktiv. Der Test ruft die Schaltflächen über Windows UI Automation ohne automatische Fokussierung auf. Er zählt Fensterwechsel während der direkten Zielprüfung und beim Einfügen. Beim Einfügen prüft er zusätzlich den Zähler der Zwischenablage. Die Steuerbefehle kommen in diesem Test als Text über die lokale Verbindung. Physische Maus- und Tastatureingaben, weitere Office-Versionen und das Verhalten bei AutoSpeichern mit anderen Personen sind offen.

**Spracherkennung.** Separat lief die mitgelieferte Whisper-Version mit zwölf künstlichen Aufnahmen von Microsoft Hedda Desktop. Vor der Korrektur kam keiner der acht Befehle richtig an. Mit dem deutschen Wortschatz und der Behandlung von Satzzeichen funktionierten alle vier mit „Ghost“. Bei „Ghost Cursor“ scheiterten alle vier. Keiner der vier gewöhnlichen Sätze löste eine Folienaktion aus. Der Test endet bei der erkannten Position oder dem Abbruch. Er misst weder ein echtes Mikrofon noch die Erkennungsrate für andere Stimmen.

Zum Wiederholen unter Windows mit .NET 10 SDK, Node 24, Excel und PowerPoint zuerst die Abhängigkeiten installieren. Vor dem Office-Test PowerPoint und GhostCursor schließen. Der Test öffnet eigene Fenster und erzeugt neue Dateien unter `../work/field`. Für den separaten Sprachtest werden die entpackte Windows-Anwendung unter `dist/win-unpacked` und die genannte Windows-Stimme benötigt.

```powershell
dotnet build ghost/Tests/GhostChecks.csproj -c Release
dotnet publish ghost/GhostCursor.csproj -c Release --no-self-contained
node scripts/ghost-slide-review.js --office-test
node scripts/ghost-slide-speech.js
```

Der Befehl für den parallelen Zugriff steht im nächsten Abschnitt. Die Ergebnisse von Vorschau 4 bleiben als Vergleich erhalten.

## Gleichzeitig in einer geöffneten Präsentation arbeiten

Vorschau 4 wurde mit einer echten PowerPoint-Instanz auf dem Windows-Desktop geprüft. Die Ausgangspräsentation hatte 20 Folien. Alle Daten, Bearbeitungsschritte und Modelltexte für diesen Test lagen lokal vor. Die neue Prüfung benötigt keine Anmeldung, kein Mikrofon, keine Cloud-Sitzung und keine simulierten Tastatur- oder Mauseingaben.

Im ersten Lauf wechselten Text, Serie und Diagramm die Folie und verloren die Auswahl. Beim Diagramm aktivierte PowerPoint zusätzlich Excel. Das fiel erst durch die Aufzeichnung von Vordergrundwechseln auf. Im abschließenden Test bestanden drei Durchläufe mit je 38 Prüfungen.

| Prüfaufgabe | Ergebnis |
| --- | --- |
| Text, Serie, Balken-, Linien- und Säulendiagramm hinter einer befüllten Folie ergänzen | Aktuelle Folie und Textauswahl blieben erhalten. Kein gemeldeter Wechsel zu einem anderen Fenster und unveränderter Zwischenablage-Zähler. |
| Während einer Folienserie zur ursprünglichen Folie 15 wechseln und Text ändern | Die Serie blieb hinter der bestätigten Folie 2. Text und Auswahl blieben erhalten. |
| Zwei getrennte Automatisierungszugriffe auf dieselbe geöffnete Präsentation | Während GhostCursor fünf Folien einfügte, ergänzte der zweite Zugriff elf Textteile auf der ursprünglichen Folie 17. Alle elf kamen in jedem der drei Läufe während des Auftrags an. Die Form blieb ausgewählt. |
| Abbrechen oder die neu angelegte Folie selbst übernehmen | Die unberührte Ergänzung wurde beim Abbruch zurückgenommen. Die übernommene Folie mit dem eigenen Text blieb bestehen. |
| Speichern, schließen und erneut öffnen | Alle 20 ursprünglichen Folien und drei native Diagramme blieben erhalten. Zusätzlich wurden die eingebetteten Arbeitsmappen unabhängig gegen die Ausgangsdaten geprüft. |

Die bearbeitete Präsentation bleibt im selben Fenster geöffnet. Für ein Diagramm auf einer **neuen** Folie erzeugt GhostCursor kurz eine lokale Einzelfolie mit der ausgewählten Tabelle und fügt sie in PowerPoint ein. Die Quelldatei wird dabei nicht exportiert. Der frühere Weg für eine leere Zielfolie konnte Excel aktivieren. Vorschau 10 verwendet auch bei einer leeren Ausgangsfolie den Import auf einer neuen Folie.

Die Eingaben erfolgen über das PowerPoint-Objektmodell. Das misst keine verpassten physischen Anschläge, keine Verzögerung beim Ziehen mit der Maus und keinen Sprachdialog. Die Auswahl wird an Prüfpunkten kontrolliert. Der Test zählt Fensterwechsel während des Vorgangs. Er belegt keine allgemeine Konfliktfreiheit. Rein optische Änderungen an einer inzwischen wieder verlassenen Folie sind durch die Struktur- und Textprüfung nur teilweise erkennbar.

Zum Wiederholen PowerPoint schließen, die Tests wie unten bauen und einen neuen Ordner verwenden. Der Test öffnet sein eigenes Fenster. Er bricht ab, wenn bereits ein PowerPoint-Prozess läuft.

```powershell
& ./ghost/Tests/bin/Release/net10.0-windows/GhostChecks.exe --field-slides ../work/field/gleichzeitig
```

## Aus einer Statistik wird eine Präsentation

Die Aufgabe war, auf einer bestehenden Titelfolie aufzubauen und ein bearbeitbares Diagramm einzufügen. Grundlage waren sechs Energieträger aus der [Mitteilung 073 des Statistischen Bundesamts vom 6. März 2026](https://www.destatis.de/DE/Presse/Pressemitteilungen/2026/03/PD26_073_43312.html). Die Werte für 2024 sind endgültig, die für 2025 vorläufig. Die Auswahl bildet nur einen Teil der Netzeinspeisung ab.

| Frage zur Auswahl | Ergebnis |
| --- | --- |
| Welche Menge stieg am stärksten? | Photovoltaik um 10,4 Mrd. kWh |
| Welche Menge sank am stärksten? | Windkraft um 5,0 Mrd. kWh |
| Welcher prozentuale Rückgang war am größten? | Wasserkraft mit 22,5 % |

Die Differenzen beruhen auf gerundeten Mengen. Die prozentualen Veränderungen stammen direkt aus der amtlichen Tabelle. Durch erneutes Rechnen aus gerundeten Werten könnten andere Prozentsätze entstehen.

Der Test erzeugt eine Arbeitsmappe in Excel und markiert reale Zellbereiche. Er prüft die Erkennung, ändert einen Wert nach der Auswahl und kontrolliert, ob der veraltete Auftrag gestoppt wird. Bei Filtern, ausgeblendeten Zeilen oder Spalten lehnt GhostCursor den betroffenen Bereich insgesamt ab. Auch gemischte Prozent- und Mengenformate werden abgewiesen.

Der Test baut die Titelfolie aus den ermittelten Aussagen auf und ruft anschließend die Einfügefunktion für das native Diagramm auf. Alle 15 Prüfungen bestanden. Nach erneutem Öffnen in PowerPoint stimmten zwölf Werte, sechs Kategorien und beide Datenreihen. Beim lokalen Abgleich wurden die Dateien zusätzlich unabhängig vom Programm ausgelesen und mit den Quelldaten verglichen. Die gestaltete Titelfolie gehört zum Testaufbau. Der separate Folienexport zeigt die automatisch erstellten Folien.

## Eine Testeinladung schreiben und in Word weiterarbeiten

Zwei Durchläufe über das in Opensky verbundene ChatGPT-Konto verwendeten dasselbe öffentliche Briefing mit 2.620 Zeichen. Es bezieht sich absichtlich auf die frühere Vorschau 0.6.0-preview.2. Die Aufgabe war eine kurze Einladung mit Voraussetzungen, Datenschutz, Testschritten und Rückmeldewunsch.

| Messung | Erster Entwurf | Nach Präzisierung des Auftrags |
| --- | ---: | ---: |
| Dauer von Anfrage bis Dateikontrolle | 9,7 s | 8,9 s |
| Automatisch erfüllte Kriterien | 9 von 11 | 10 von 11 |
| Zeichen bei einheitlichen Zeilenumbrüchen | 1.115 | 1.267 |
| Erforderlicher KI-Schritt klar benannt | nein | ja |
| Höchstens 1.100 Zeichen | nein | nein |

Während der Anfrage ergänzte die Testautomatisierung eine lokale Notiz in Word, markierte sie und wechselte intern die Entwurfsansicht. Vor und nach dem Eintreffen der Antwort stimmten Vordergrundfenster und Zwischenablage-Zähler überein. Die Auswahl, die Notiz und die gewählte Variante blieben erhalten. Word öffnete die exportierten Entwürfe mit dem erwarteten Text. Keine Mail wurde verschickt.

Der erste Entwurf ließ den Testschritt mit ChatGPT optional erscheinen. Die zweite Antwort war eindeutiger, fiel aber länger aus. Die Bearbeitung in der Vorschau wurde mit der gespeicherten zweiten Antwort und einer redaktionell gekürzten Fassung mit 918 Zeichen geprüft. Die Kürzung erfolgte lokal, ohne weitere Modellanfrage.

Die Prüfungen verbinden echte Office-Fenster mit dem Programmcode für Auswahl, Anfrage und Export. Die Oberfläche wird separat mit einer simulierten Antwort geprüft. Die Messpunkte schließen eine kurze Unterbrechung dazwischen nicht aus. Zwei Antworten reichen nicht für eine allgemeine Erfolgsquote.

## Wiederholen unter Windows

Vorausgesetzt sind ein vollständiger Checkout mit installiertem Projekt, .NET 10 SDK und die jeweiligen Office-Desktopprogramme. Die Tests aktivieren eigene Fenster. Speichere offene Arbeit und schließe die Office-Anwendungen vor dem Test. Verwende für den Stromvergleich einen neuen Ausgabeordner.

```powershell
dotnet build ghost/Tests/GhostChecks.csproj -c Release
$checks = "./ghost/Tests/bin/Release/net10.0-windows/GhostChecks.exe"
& $checks --field-energy ../work/field/stromvergleich
```

Der Mailtest erfordert eine ausdrückliche Freigabe und ein verbundenes ChatGPT-Konto. Nur der bewusste Aufruf von `node scripts/ghost-practice.js --live-chatgpt` startet diesen Test mit einer echten Anfrage. Das kann Abo-Kontingent verbrauchen. Das Skript prüft den ausgewählten Text vor der Übertragung gegen das festgelegte öffentliche Briefing.

Zur Offline-Prüfung ersetze `word-ORDNER` durch den ausgegebenen Ordnernamen und nutze `node scripts/ghost-practice.js --review word-ORDNER`. Rückgabewert 2 bedeutet, dass mindestens ein Kriterium offen ist. Lies auch den Entwurf selbst. Die Wortprüfung kann den Sinn einzelner Anweisungen nicht beurteilen. Für die lokale Nachbearbeitung erwartet `--edit-mail` im Testordner die gespeicherte Antwort und eine Datei `Redaktion.txt`.

Die Laufordner enthalten lokale Testdaten. Halte sie einschließlich der Office-Metadaten und Profildateien aus dem öffentlichen Repository heraus.
