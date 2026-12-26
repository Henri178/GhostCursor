# GhostCursor im Praxistest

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
