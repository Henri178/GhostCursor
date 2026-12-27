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

Wähle ab Version 0.2 **GhostCursor: Zeile auch bei Tabwechsel vormerken**. Damit kannst du in bis zu vier geöffneten Dokumenten je eine Stelle vormerken. Nutze beim Warten je einen eigenen Ordner. Kehre vor der Prüfung zum ursprünglichen Tab zurück und lass das Dokument in nur einer Editorgruppe sichtbar. Nach dem Öffnen der Vorschau beendet ein erneuter Wechsel den Vorgang. In der Statusleiste siehst du die Vormerkung des gerade aktiven Dokuments.

## Grenzen

Die Vormerkung gilt für eine Stelle und läuft nach zwei Minuten ab. Änderungen oberhalb verschieben die Stelle. Beim normalen Vormerken führt ein Wechsel zum Abbruch. Bei Eingaben in die Zielzeile oder bei Änderungen während der Prüfung bricht der Vorgang ab. Eine aktive Auswahl in der Zielzeile verhindert das Einfügen. Der Text gelangt als Klartext in den offenen Puffer. Für Quellcode gelten die normalen Regeln des Editors und des Projekts.

Im Wartemodus beobachtet die Erweiterung Dateinamen im gewählten Ordner ohne Unterordner. Sie berücksichtigt neu hinzugekommene Dateien nach dem Muster **GhostCursor - *.txt**. Der Name allein belegt die Herkunft einer Datei nicht. Der Inhalt wird erst beim Prüfen gelesen und vor dem Einfügen erneut verglichen. Die Erweiterung öffnet keine Netzwerkverbindung und löst weder Speichern noch Ausführen aus. Die exportierte Datei bleibt im gewählten Ordner. Bestehende AutoSave- und Synchronisierungseinstellungen des Editors können Änderungen weiterverarbeiten.
