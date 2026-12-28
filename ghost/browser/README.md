# GhostCursor für den Browser

Mit dieser separaten Erweiterung kannst du einen lokal gespeicherten Entwurf einmal in ein **leeres mehrzeiliges Textfeld** eines anderen Tabs einfügen. Sie funktioniert unabhängig von der Windows-Leiste. Der Teststand 0.1.0 wurde mit Chrome for Testing unter Windows geprüft.

## Einrichten

1. Entpacke die Browser-ZIP in einen eigenen lokalen Ordner. Alternativ verwende direkt den Ordner `ghost/browser` des geprüften Quellcodes. Im ausgewählten Ordner muss die Datei `manifest.json` liegen.
2. Öffne in Chrome `chrome://extensions` und schalte für den lokalen Test den Entwicklermodus ein. Wähle **Entpackte Erweiterung laden** und den Ordner aus Schritt 1. Hefte GhostCursor bei Bedarf an die Symbolleiste.
3. Verwende für den ersten Test ein separates Browserprofil und die Beispielseite unten. Du kannst die Erweiterung über die Erweiterungsverwaltung wieder entfernen.

Eine Installation über einen Store gibt es für diesen Teststand noch nicht. Die Windows-App installiert keine Browser-Erweiterung.

## Vom Bericht ins Formular

1. Wähle in GhostCursor **Parallel → Bericht → Speichern unter … → Editor (\*.txt)**. Prüfe Inhalt und Pfad und bestätige **Textdatei anlegen**. Eine vorhandene UTF-8-Textdatei geht ebenfalls. Wähle nur Inhalte, die die Zielseite erhalten darf.
2. Klicke auf einer vertrauten HTTPS-Seite in ein leeres, beschriftetes mehrzeiliges Textfeld. Klicke dann auf das Symbol von GhostCursor. Das Formular bleibt im vorherigen Tab geöffnet.
3. Prüfe die **Website und Feldbezeichnung** im neuen Tab. Wähle die Datei. Vergleiche den vollständigen Entwurf mit dem gewünschten Text. Du hast ab der Feldwahl zwei Minuten.
4. **Im Hintergrund einfügen** überträgt den Text einmal in das vorgemerkte Feld. Um in Word oder einer anderen Anwendung weiterzuschreiben, setze vorher das Häkchen **Erst beim Wechsel in ein anderes Fenster einfügen**. Bestätige **Für Fensterwechsel freigeben** und wechsle innerhalb von zwölf Sekunden in ein anderes Fenster. Lass den Prüftab geöffnet.
5. Kehre nach der Bestätigung zum Formular zurück. Kontrolliere den Text direkt auf der Seite. Bei einer unklaren Rückmeldung prüfe zuerst das Feld. GhostCursor wiederholt die Eingabe nicht.

**Abbrechen** verwirft die Prüfung vor dem Einfügen. Ein Wechsel zu einem anderen Tab desselben Fensters macht die Vormerkung ungültig. Eine bereits erfolgte Eingabe kann GhostCursor nicht zurückholen.

## Lokale Übung

Im Projektordner mit Node.js 24 startet `node ghost/Tests/browser-demo.cjs` die Übung. Liegt die Datei separat im Testpaket, reicht dort `node browser-demo.cjs`. Öffne die angezeigte Adresse mit `127.0.0.1` in deinem Testprofil. Klicke auf **Jahresvergleich** und wähle den Testbericht. Prüfe, dass unter **Eigene Notizen** weiterhin „Rückfrage“ steht. Wiederhole die Übung mit **Abbrechen**. Mit Strg+C beendest du den lokalen Server. Nach 15 Minuten endet er automatisch.

## Datenschutz und Grenzen

- Die Erweiterung erhält mit `activeTab` und `scripting` nach deinem Klick Zugriff auf den ausgewählten Tab. Sie nutzt keine dauerhaften Website-Rechte, keine Zwischenablage, keinen eigenen Netzwerkdienst und keinen Zugriff auf andere lokale Dateien. Die gewählte Datei bleibt auf deiner Festplatte.
- Die Prüfung bindet die Eingabe an das ursprüngliche Dokument und das konkrete Element. Sie legt keine Historie an. Beim Abbrechen oder Abschließen werden der Entwurf und die Zielanzeige im Prüftab geleert. Der Browser kann besuchte Seiten und zuletzt gewählte Dateien selbst verwalten.
- Unterstützt sind normale sichtbare HTML-Textbereiche im Hauptdokument einer HTTPS-Seite oder der lokalen Übung. Es gelten höchstens 4.000 UTF-16-Einheiten, 16.000 Byte und die Grenzen des Felds. Einfache Eingabefelder, Rich-Text-Editoren, eingebettete Frames, ausgefüllte, gesperrte und verdeckte Felder bleiben außen vor. Passwort-, Zahlungs- und Codefelder werden nach erkennbaren Merkmalen abgelehnt. Die Prüfung kann vertrauliche Inhalte nicht zuverlässig erkennen.
- GhostCursor setzt einen Feldwert und meldet der Seite eine Eingabe. Es klickt auf keine Senden-Schaltfläche. **Die Website kann den Text sofort automatisch speichern, weitergeben oder versenden.** Verwende die Erweiterung nur auf Seiten, denen du vertraust. Eine spätere Änderung durch die Website, Synchronisierung oder eine weitere Erweiterung bleibt möglich.
