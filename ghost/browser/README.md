# GhostCursor für den Browser

Mit dieser separaten Erweiterung kannst du einen lokal gespeicherten Entwurf einmal in ein **leeres mehrzeiliges Textfeld** eines anderen Tabs einfügen. Sie funktioniert unabhängig von der Windows-Leiste. Version 0.2.0 unterstützt Textbereiche und ausdrücklich als reine Texteingabe ausgewiesene Editoren. Du kannst im selben Browserfenster an einer anderen Seite weiterschreiben.

## Einrichten

1. Entpacke die Browser-ZIP in einen eigenen lokalen Ordner. Alternativ verwende direkt den Ordner `ghost/browser` des geprüften Quellcodes. Im ausgewählten Ordner muss die Datei `manifest.json` liegen.
2. Öffne in Chrome `chrome://extensions` und schalte für den lokalen Test den Entwicklermodus ein. Wähle **Entpackte Erweiterung laden** und den Ordner aus Schritt 1. Hefte GhostCursor bei Bedarf an die Symbolleiste.
3. Verwende für den ersten Test ein separates Browserprofil und die Beispielseite unten. Du kannst die Erweiterung über die Erweiterungsverwaltung wieder entfernen.

Eine Installation über einen Store gibt es für diesen Teststand noch nicht. Die Windows-App installiert keine Browser-Erweiterung.

## Vom Bericht ins Formular

1. Wähle in GhostCursor **Parallel → Bericht → Speichern unter … → Editor (\*.txt)**. Prüfe Inhalt und Pfad und bestätige **Textdatei anlegen**. Eine vorhandene UTF-8-Textdatei geht ebenfalls. Wähle nur Inhalte, die die Zielseite erhalten darf.
2. Klicke auf einer vertrauten HTTPS-Seite in ein leeres, beschriftetes mehrzeiliges Textfeld. Klicke dann auf das Symbol von GhostCursor. Das Formular bleibt im vorherigen Tab geöffnet.
3. Prüfe **Website, Feldtyp und Feldbezeichnung** im neuen Tab. Wähle die Datei. Vergleiche den vollständigen Entwurf mit dem gewünschten Text. Du hast ab der Feldwahl zwei Minuten.
4. Wähle die passende Arbeitsweise und bestätige mit der grünen Schaltfläche. Die Wahl gilt nur für diese Einfügung.
5. Kehre nach der Bestätigung zum Formular zurück. Kontrolliere den Text direkt auf der Seite. Bei einer unklaren Rückmeldung prüfe zuerst das Feld. GhostCursor wiederholt die Eingabe nicht.

| Arbeitsweise | Was danach passiert |
| --- | --- |
| **Direkt nach der Freigabe** | Lass die Prüfung sichtbar. **Im Hintergrund einfügen** überträgt den Text einmal in das vorgemerkte Feld. |
| **Beim Wechsel zum Arbeitstab** | Öffne vorab einen zweiten Tab zum Weiterarbeiten. Wähle **Für Tabwechsel freigeben** und wechsle innerhalb von zwölf Sekunden in diesen Arbeitstab im selben Fenster. Lass ihn während der Einfügung aktiv. Das Formular und die Prüfung bleiben im Hintergrund. |
| **Beim Wechsel des Fensters** | Wähle **Für Fensterwechsel freigeben** und wechsle innerhalb von zwölf Sekunden in ein anderes Fenster, zum Beispiel nach Word. Lass die Prüfung als ausgewählten Tab im Browser geöffnet. |

**Abbrechen** oder **Esc** im Prüftab verwirft die Prüfung vor dem Einfügen. Die Rückkehr zum Formular, ein erneuter Wechsel während der Wartezeit und das Schließen oder Verschieben der beteiligten Tabs in ein anderes Fenster beenden die Vormerkung. Eine bereits übertragene Eingabe kann GhostCursor nicht zurückholen. Prüfe bei fehlender Rückmeldung zuerst das Formular.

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
- Die Eingabe muss im Hauptdokument einer HTTPS-Seite oder der lokalen Übung liegen. Es gelten höchstens 4.000 UTF-16-Einheiten, 16.000 Byte und die Grenzen des Felds. Einfache Eingabefelder, Rich-Text-Editoren, eingebettete Frames, ausgefüllte, gesperrte und verdeckte Felder bleiben außen vor. Passwort-, Zahlungs- und Codefelder werden nach erkennbaren Merkmalen abgelehnt. Die Prüfung kann vertrauliche Inhalte nicht zuverlässig erkennen.
- GhostCursor setzt einen Feldwert und meldet der Seite eine Eingabe. Es klickt auf keine Senden-Schaltfläche. **Die Website kann den Text sofort automatisch speichern, weitergeben oder versenden.** Verwende die Erweiterung nur auf Seiten, denen du vertraust. Eine spätere Änderung durch die Website, Synchronisierung oder eine weitere Erweiterung bleibt möglich.
