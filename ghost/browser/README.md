# GhostCursor für den Browser

Mit dieser separaten Erweiterung kannst du einen Entwurf im Hintergrund in ein leeres mehrzeiliges Textfeld einfügen. Seit Version 0.3.0 kann die Erweiterung außerdem eine **Leerzeile zwischen zwei Absätzen** eines Textbereichs füllen. Seit Version 0.4.0 kannst du auch einen **leeren Absatz** in einem einfachen formatierten Text ergänzen. Währenddessen kannst du in einem anderen Tab oder in Word weiterschreiben. Die Erweiterung funktioniert unabhängig von der Windows-Leiste.

## Einrichten

1. Entpacke die Browser-ZIP in einen eigenen lokalen Ordner. Alternativ verwende direkt den Ordner `ghost/browser` des geprüften Quellcodes. Im ausgewählten Ordner muss die Datei `manifest.json` liegen.
2. Öffne in Chrome `chrome://extensions` und schalte für den lokalen Test den Entwicklermodus ein. Wähle **Entpackte Erweiterung laden** und den Ordner aus Schritt 1. Hefte GhostCursor bei Bedarf an die Symbolleiste.
3. Verwende für den ersten Test ein separates Browserprofil und die Beispielseite unten. Du kannst die Erweiterung über die Erweiterungsverwaltung wieder entfernen.

Eine Installation über einen Store gibt es für diesen Teststand noch nicht. Die Windows-App installiert keine Browser-Erweiterung.

## Vom Bericht ins Formular

1. Wähle in GhostCursor **Parallel → Bericht → Speichern unter … → Editor (\*.txt)**. Prüfe Inhalt und Pfad und bestätige **Textdatei anlegen**. Eine vorhandene UTF-8-Textdatei geht ebenfalls. Wähle nur Inhalte, die die Zielseite erhalten darf.
2. Klicke auf einer vertrauten HTTPS-Seite in ein leeres, beschriftetes mehrzeiliges Textfeld. Klicke dann auf das Symbol von GhostCursor. Das Formular bleibt im vorherigen Tab geöffnet.
3. Prüfe **Website, Feldtyp und Feldbezeichnung** im neuen Tab. Wähle die Datei. Vergleiche den vollständigen Entwurf mit dem gewünschten Text. Du hast ab der Feldwahl zwei Minuten.
4. Bei längeren Entwürfen bringt dich **Weiterlesen ↓** mit einer Zeile Überlappung bis zum Ende. Mit **Zum Anfang ↑** kehrst du nach oben zurück. Du kannst im Text auch scrollen. Wähle bei Bedarf **Bearbeiten**, ändere den Entwurf und klicke **Änderung prüfen**. **Verwerfen** verwirft die laufende Bearbeitung. **Original** stellt die geladene Fassung wieder her. Die Quelldatei bleibt unverändert. Eine andere Datei ersetzt die bisherige Fassung.
5. Wähle die passende Arbeitsweise und bestätige mit der grünen Schaltfläche. Die Wahl gilt nur für diese Einfügung.
6. Kehre nach der Bestätigung zum Formular zurück. Kontrolliere den Text direkt auf der Seite. Bei einer unklaren Rückmeldung prüfe zuerst das Feld. GhostCursor wiederholt die Eingabe nicht.

| Arbeitsweise | Was danach passiert |
| --- | --- |
| **Direkt nach der Freigabe** | Lass die Prüfung sichtbar. **Im Hintergrund einfügen** überträgt den Text einmal in das vorgemerkte Feld. |
| **Beim Wechsel zum Arbeitstab** | Öffne vorab einen zweiten Tab zum Weiterarbeiten. Wähle **Für Tabwechsel freigeben** und wechsle innerhalb von zwölf Sekunden in diesen Arbeitstab im selben Fenster. Lass ihn während der Einfügung aktiv. Das Formular und die Prüfung bleiben im Hintergrund. |
| **Beim Wechsel des Fensters** | Wähle **Für Fensterwechsel freigeben** und wechsle innerhalb von zwölf Sekunden in ein anderes Fenster, zum Beispiel nach Word. Lass die Prüfung als ausgewählten Tab im Browser geöffnet. |

**Abbrechen** oder **Esc** im Prüftab verwirft die Prüfung vor dem Einfügen. Die Rückkehr zum Formular, ein erneuter Wechsel während der Wartezeit und das Schließen oder Verschieben der beteiligten Tabs in ein anderes Fenster beenden die Vormerkung. Eine bereits übertragene Eingabe kann GhostCursor nicht zurückholen. Prüfe bei fehlender Rückmeldung zuerst das Formular.

## Eine Lücke im Entwurf ergänzen

1. Schreibe im Feld **Jahresvergleich** der Übung einen Titel. Drücke zweimal Enter und schreibe einen Schlusssatz. Setze den Cursor wieder in die vollständig leere zweite Zeile. Markiere dabei keinen Text.
2. Klicke auf GhostCursor. Wähle die Textdatei und korrigiere sie bei Bedarf. Prüfe, dass **Leerzeile 2** angezeigt wird. Gezählt werden Zeilenumbrüche, unabhängig davon, wie der Browser den Text auf dem Bildschirm umbricht.
3. Bestätige die Zeile über das Kontrollkästchen. Jede Überarbeitung und jeder Dateitausch erfordern eine neue Bestätigung. Wähle eine Arbeitsweise und gib die Einfügung frei.

Der Text vor und nach der Lücke bleibt im Zieltab. Erst wenn Inhalt und Cursorposition noch übereinstimmen, wird an der vorgemerkten Stelle eingefügt. Die Zeile darf keine Leerzeichen enthalten. Die erste und die letzte Zeile sind ausgeschlossen. Das vorhandene Feld darf bis zu 16.000 UTF-16-Einheiten enthalten. Das Gesamtergebnis muss in das Feld passen. Bei Nur-Text-Editoren ist weiterhin ein vollständig leeres Ziel erforderlich.

## Den zweiten Absatz im Teambericht füllen

1. Klicke in der Übung unter **Teambericht** auf die leere Zeile zwischen der Überschrift und „Rückfragen am Freitag“. Wähle das Erweiterungssymbol.
2. Prüfe **Teambericht**, **Formatierter Text** und **Absatz 2**. Wähle deine Textdatei. Nach jeder Korrektur musst du den Absatz erneut bestätigen.
3. Bestätige den Absatz, gib den Text frei und schreibe bei Bedarf im Arbeitstab weiter. Kontrolliere anschließend den Bericht. Der Text steht zwischen der fett und der kursiv gesetzten Passage. Zeilenumbrüche bleiben im selben Absatz. Auch Zeichen wie `<em>` stehen dort als Text.

Mit Version 0.4.0 funktionieren einfache, beschriftete Editoren aus höchstens 100 direkt aufeinanderfolgenden Absätzen. Der gewählte Absatz muss leer und sichtbar sein und Leerraum erhalten. Wenn sich der Cursor verschiebt oder ein anderer Absatz im Editor geändert wird, verfällt die Vormerkung. Wenn die Webseite unmittelbar nach der Einfügung den Bericht umschreibt, fordert GhostCursor dich zur Kontrolle auf.

## Lokale Übung

Im Projektordner mit Node.js 24 startet `node ghost/Tests/browser-demo.cjs` die Übung. Liegt die Datei separat im Testpaket, reicht dort `node browser-demo.cjs`. Öffne die angezeigte Adresse mit `127.0.0.1` in zwei Tabs deines Testprofils.

1. Im ersten Tab klickst du in **Projektvermerk**. Öffne GhostCursor, wähle den Testbericht und **Beim Wechsel zum Arbeitstab**.
2. Prüfe das Ziel und klicke **Für Tabwechsel freigeben**. Wechsle direkt zum zweiten Testtab und schreibe dort unter **Eigene Notizen** weiter.
3. Sieh im Prüftab nach dem Ergebnis. Prüfe im ersten Tab, ob der Bericht unter **Projektvermerk** steht und unter **Eigene Notizen** weiterhin „Rückfrage“ steht. Wiederhole die Übung mit **Jahresvergleich** und **Abbrechen**.

Mit Strg+C beendest du den lokalen Server. Nach 15 Minuten endet er automatisch. Die Seite hat keine Speicherfunktion.

## Datenschutz und Grenzen

- Die Erweiterung erhält mit `activeTab` und `scripting` nach deinem Klick Zugriff auf den ausgewählten Tab. Sie nutzt keine dauerhaften Website-Rechte, keine Zwischenablage, keinen eigenen Netzwerkdienst und keinen Zugriff auf andere lokale Dateien. Die gewählte Datei bleibt auf deiner Festplatte.
- Die Prüfung bindet die Eingabe an das ursprüngliche Dokument und das konkrete Element. Sie legt keine Historie an. Beim Abbrechen oder Abschließen werden der Entwurf und die Zielanzeige im Prüftab geleert. Der Browser kann besuchte Seiten und zuletzt gewählte Dateien selbst verwalten.
- Unterstützt sind sichtbare `textarea`-Felder und leere `div`-Elemente mit `contenteditable="plaintext-only"`, `role="textbox"`, `aria-multiline="true"` und einer eindeutigen Beschriftung über `aria-label` oder `aria-labelledby`. Eine einzelne leere `br`-Zeile ohne Attribute ist zulässig. Der Inhalt wird als reiner Text eingesetzt.
- Bei der Leerzeile hält die Erweiterung zum Vergleich den vorhandenen Feldinhalt vorübergehend im isolierten Skript des Zieltabs. Der Prüftab erhält die Zeilennummer. Die ursprüngliche Datei wird auch bei einer Überarbeitung vor dem Einfügen erneut geprüft.
- Für den Absatzmodus braucht das entsprechend beschriftete `div` den Wert `contenteditable="true"`. Zulässig sind direkte `p`-Elemente mit Text, einfachen `br`-Umbrüchen und einstufiger Hervorhebung über `b`, `strong`, `i` oder `em`. Die inneren Elemente dürfen keine Attribute haben. Der Prüftab erhält die Absatznummer. Die anderen Absätze bleiben im Zieltab.
- Die Eingabe muss im Hauptdokument einer HTTPS-Seite oder der lokalen Übung liegen. Für den Entwurf gelten höchstens 4.000 UTF-16-Einheiten, 16.000 Byte und die Grenzen des Felds. Einfache Eingabefelder, komplexe Dokumenteditoren, eingebettete Frames, gesperrte und verdeckte Felder bleiben außen vor. Passwort-, Zahlungs- und Codefelder werden nach erkennbaren Merkmalen abgelehnt. Die Prüfung kann vertrauliche Inhalte nicht zuverlässig erkennen.
- **Nach deiner Freigabe erhält die Website den Text bereits zur Prüfung.** Seit Version 0.3.1 kann die Seite die Eingabe mit `beforeinput` ablehnen oder selbst bearbeiten. GhostCursor prüft Feld, Zeit und Schreibposition danach erneut. Bei einem Konflikt bleibt die Eingabe der Seite erhalten. Diese Prüfung betrifft die unmittelbare Reaktion der Seite. Spätere Änderungen durch die Website, Synchronisierung oder andere Erweiterungen bleiben möglich.
- GhostCursor klickt auf keine Senden-Schaltfläche. Die Website kann den Text trotzdem sofort speichern, weitergeben oder versenden, selbst bei einer Ablehnung. Wähle nur vertrauenswürdige Ziele. Prüfe bei einer Ablehnung das Feld vor einem neuen Versuch.
