# GhostCursor für VS Code

Mit dieser Erweiterung kannst du in einem lokalen Dokument weiterschreiben, während GhostCursor einen Bericht vorbereitet. Einfügen und Speichern bleiben zwei getrennte Entscheidungen.

## Erste Übergabe

1. Installiere die VSIX über **Erweiterungen → … → Aus VSIX installieren**. Öffne eine lokale Textdatei in einem vertrauenswürdigen Fenster.
2. Setze den Cursor in eine ganz leere Zeile. Öffne mit **Strg+Umschalt+P** die Befehlspalette und wähle **GhostCursor: Leere Zeile vormerken**.
3. Wähle **Auf nächsten Export warten** und einen lokalen Übergabeordner. Schreib im selben Editor in einer anderen Zeile weiter.
4. Wähle in GhostCursor ab Vorschau 6 **Parallel → Bericht → Speichern unter … → Editor (*.txt)**. Verwende im gewählten Ordner einen neuen Dateinamen wie **GhostCursor - Bericht.txt**. Bestätige den Export.
5. Klicke in VS Code auf **GhostCursor · Zeile … prüfen**. Prüfe Ziel, Quelle und Text. Mit **Text einfügen** übernimmst du den Entwurf. Die Änderung lässt sich mit **Strg+Z** rückgängig machen.

Über **Textdatei auswählen** kannst du auch eine vorhandene lokale UTF-8-Datei mit bis zu 4.000 Zeichen vormerken. Die Befehle **Text prüfen** und **Vormerkung abbrechen** stehen auch in der Befehlspalette.

## Während der Vorbereitung in andere Tabs wechseln

Wähle ab Version 0.2 **GhostCursor: Zeile auch bei Tabwechsel vormerken**. Damit kannst du in bis zu vier geöffneten Dokumenten je eine Stelle vormerken. Nutze beim Warten je einen eigenen Ordner. Für **Text prüfen** kehrst du zum ursprünglichen Tab zurück. Nach dem Öffnen der Vorschau beendet ein erneuter Wechsel den Vorgang.

## Vier Vormerkungen im Blick behalten

Ab Version 0.4 öffnet **GhostCursor: Vormerkungen verwalten** eine Liste mit Zieldokument, Zeile und aktuellem Stand. Bei mehreren Vormerkungen erreichst du sie auch über die Anzahl in der Statusleiste. Die Liste zeigt an, welche Dokumente auf einen Export warten und welche schon bereit sind.

- Wähle eine Vormerkung und **Diese Vormerkung abbrechen**, um genau diesen Auftrag zu beenden. Dein Arbeitsdokument bleibt aktiv. Die exportierte Datei bleibt erhalten.
- Für ein sichtbares Ziel kannst du **Text prüfen** oder **Text im zweiten Editor prüfen** wählen. Vor der Übernahme erscheint die vollständige Textvorschau. Die Listenauswahl allein fügt nichts ein.
- Bei einem ausgeblendeten Ziel kannst du die Vormerkung beenden. Zum Einfügen öffne die Zielansicht und setze den Cursor in eine andere Zeile.
- Eine geänderte Position, ein neuer Export, eine inzwischen geöffnete Prüfung oder der Ablauf der Frist machen eine alte Listenauswahl ungültig. Wenn du eine neue Dateiauswahl abbrichst, bleibt eine noch gültige frühere Vormerkung bestehen.

## Im zweiten Editor einfügen

Ab Version 0.3 kannst du rechts an deinen Notizen arbeiten und links einen Bericht ergänzen. Beide Dokumente müssen im selben VS-Code-Fenster sichtbar sein.

1. Öffne den Bericht links. Setze den Cursor in eine leere Zeile und wähle **GhostCursor: Zeile auch bei Tabwechsel vormerken**. Wähle eine Textdatei oder warte auf einen neuen Export.
2. Setze den Cursor im Bericht in eine andere Zeile. Öffne deine Notizen in der zweiten Editorgruppe und arbeite dort weiter.
3. Sobald der Export vorliegt, wähle **GhostCursor: Text im zweiten Editor prüfen**. Ohne eigene Vormerkung rechts erscheint auch **GhostCursor · Zweiten Editor prüfen** in der Statusleiste. Gibt es mehrere geeignete Ziele, wähle die gewünschte Datei.
4. Vergleiche Zeile, Zielpfad, Quelle und Text. **Im anderen Editor einfügen** ergänzt den Bericht und lässt die Notizen aktiv. Zum Rückgängigmachen wechsle zuerst zum Bericht. **Strg+Z** wirkt im aktiven Dokument.

Die Bestätigung öffnet einen Dialog. Die Zielansicht muss während der Prüfung genau einmal sichtbar bleiben. Wechselst du den Editor, schließt die Ansicht oder bearbeitest das Zieldokument, verfällt die Freigabe. Ein verdeckter Tab lässt sich mit diesem Befehl nicht beschreiben.

## Grenzen

Die Vormerkung gilt für eine Stelle und läuft nach zwei Minuten ab. Änderungen oberhalb verschieben die Stelle. Beim normalen Vormerken führt ein Wechsel zum Abbruch. Bei Eingaben in die Zielzeile oder bei Änderungen während der Prüfung bricht der Vorgang ab. Eine aktive Auswahl in der Zielzeile verhindert das Einfügen. Der Text gelangt als Klartext in den offenen Puffer. Für Quellcode gelten die normalen Regeln des Editors und des Projekts.

Im Wartemodus beobachtet die Erweiterung Dateinamen im gewählten Ordner ohne Unterordner. Sie berücksichtigt neu hinzugekommene Dateien nach dem Muster **GhostCursor - *.txt**. Der Name allein belegt die Herkunft einer Datei nicht. Der Inhalt wird erst beim Prüfen gelesen und vor dem Einfügen erneut verglichen. Die Erweiterung öffnet keine Netzwerkverbindung und löst weder Speichern noch Ausführen aus. Die exportierte Datei bleibt im gewählten Ordner. Bestehende AutoSave- und Synchronisierungseinstellungen des Editors können Änderungen weiterverarbeiten.
