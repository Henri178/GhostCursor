# Textziele für GhostCursor

Der [Editor-Adapter](EditorFile.cs) ist ein vollständiges Beispiel für eine neue UTF-8-Datei. Öffne in Parallel eine Textvariante, wähle **Speichern unter …** und den Dateityp **Editor (*.txt)**. Wähle eine neue Datei und prüfe Pfad und Inhalt. **Verwerfen** bricht ab, **Textdatei anlegen** gibt genau diese Ausgabe frei.

## Einen Adapter ergänzen

1. Implementiere [ITextTarget](TextTargets.cs) im Windows-Projekt. `Label` nennt die konkrete Stelle, `Action` die Wirkung des Bestätigens. `Insert(string body, Func<bool> valid)` erlaubt einen vorab festgelegten Vorgang mit Klartext. Beschränke den Adapter auf diesen Vorgang. Eine Mailvorschau hat zum Beispiel keine Versandfunktion.
2. Ermittle das Ziel in [CaptureText](Panel.Text.cs) auf dem Office-Thread. Prüfe App, Prozess, Fenster, Berechtigung und Eindeutigkeit. Verwende bei einer neuen Datei die Dateiauswahl wie in [WorkCommand](Panel.Parallel.cs). Eine Rückgabe aus Modell oder Recherche darf weder das Ziel wählen noch eine Freigabe auslösen.
3. Binde den Adapter an eine `TextReview` mit festem Inhalt und einer Laufzeit von 120 Sekunden. Nur der Bestätigungsknopf der aktuellen Vorschau darf `Claim` aufrufen. `Commit` verbraucht die Freigabe auch bei einem Fehler. Die gemeinsame Generation in [Panel.Placement.cs](Panel.Placement.cs) entwertet alte Aufrufe bei Wechsel und Abbruch.
4. Prüfe `valid()` vor dem Zugriff, nach Wartezeiten und direkt vor dem Schreiben. Prüfe Identität, Sichtbarkeit, Schutz, Belegung und laufende Bearbeitung erneut. Brich bei Unsicherheit ab. Verwende die Schnittstelle der Zielanwendung. Vermeide Fokuswechsel, Tastensimulation, Zwischenablage und Wiederholungen.
5. Ergänze einen erfolgreichen Test und Konfliktfälle in [TargetChecks.cs](Tests/TargetChecks.cs). Der Editor-Test belegt den Pfad nach der Prüfung und kontrolliert den erhaltenen Inhalt. Für Office gibt es zusätzlich [FieldParallel.cs](Tests/FieldParallel.cs).

## Lokal prüfen

`dotnet run --project ghost/Tests/GhostChecks.csproj -c Release` führt die lokalen Prüfungen aus.

Für den Integrationstest müssen Word und PowerPoint geschlossen sein. Der Test legt eine eigene Excel-Instanz an, erzeugt drei neue Beispieldokumente und sendet einmal die festen Suchwörter **wind power Germany** an Europe PMC. Nutze einen neuen Ausgabeordner.

```powershell
dotnet run --project ghost/Tests/GhostChecks.csproj -c Release -- --field-parallel ../work/field/beispiel-01
```

Der Adapter wird mit dem Programm kompiliert. Die Textdatei lässt sich in einem Editor öffnen. Der Adapter hat keinen Zugriff auf offene Editorpuffer.
