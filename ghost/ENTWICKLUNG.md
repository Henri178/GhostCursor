# GhostCursor 0.6.0-preview.1 für Windows

Die folgenden Funktionen gehören zum Entwicklungsstand nach [0.5.0](https://github.com/Henri178/GhostCursor/releases/tag/ghostcursor-v0.5.0). Die bisherige Windows-EXE bleibt verfügbar.

Für den lokalen Test brauchst du Windows x64 und die .NET 10 Desktop Runtime. Beende eine bereits laufende Opensky- oder GhostCursor-Instanz und starte **GhostCursor-Opensky-x64.exe**. Die Vorschau ist unsigniert. Für bearbeitbare Office-Objekte brauchst du die entsprechenden Desktop-Apps, für Diagramme auch Excel. Teste zunächst in einer leeren Datei.

Die blaue Raute öffnet den Assistenten. Über **Quellen und Gedächtnis → Datenquellen** bestimmst du, welche Auswahlen und fertigen Antworten GhostCursor verwenden darf. Du kannst automatische Anfragen ausgeschaltet lassen.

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
