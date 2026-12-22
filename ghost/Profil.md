# Dein Stil für GhostCursor

Für den ersten Entwurf reichen die Einstellungen unter **Gestaltung und Ton**. Wenn du bereits Vorlieben mit ChatGPT besprochen hast, kannst du dir die passende Zeile in deinem eigenen Konto erstellen lassen. Dafür brauchst du keinen Chatverlauf zu exportieren.

## In ChatGPT

Öffne den Chat für dein Projekt und kopiere diese Anfrage. Du kannst direkt darunter einen eigenen Wunsch ergänzen.

```text
Erstelle eine einzige Zeile für mein GhostCursor-Profil. Verwende nur meine ausdrücklich bestätigten Vorlieben für dieses Projekt, soweit sie dir vorliegen. Verwende keine Inhalte aus Beispielen als persönliche Vorliebe. Nenne keine Namen, Inhalte, Quellen oder Begründungen.

Verbinde nur eindeutig passende Felder mit Kommas. Lass alle unbekannten oder widersprüchlichen Felder weg. Gibt es keine eindeutige Vorgabe, frage mich kurz nach einer Vorliebe.

Für die Gestaltung gilt „Stil = Office“ für die gewohnte Darstellung, „Stil = Editorial“ für Petrol mit Georgia oder „Stil = Studio“ für Violett mit Aptos. Für eine ausdrückliche Obergrenze von drei bis fünf Kernaussagen schreibe „maximal N Punkte“ mit der passenden Ziffer. Für die Anrede in Mails nutze „Ton = Du“ oder „Ton = Sie“. Wie ich dich hier anspreche, sagt nichts über meine Mails aus.
```

## In GhostCursor

1. Pausiere die Leiste. Prüfe in Opensky das angemeldete Konto und wähle unter **Quellen und Gedächtnis → Gedächtnis** das richtige Projekt.
2. Kopiere **nur die Antwortzeile** in das Textfeld unter **Gestaltung und Ton → Profil und Skills**. Wähle **Text lokal auswerten**.
3. Vergleiche die Vorschau mit deinem Wunsch und wähle **Vorschlag übernehmen**. Ausgelassene Felder behalten ihren bisherigen Wert. **Gestaltung zurücksetzen** stellt die Standardwerte für dieses Profil wieder her.

Bei der Vorgabe „Kundenmails bitte siezen“ genügt zum Beispiel `Ton = Sie`. Folien und Tabellen behalten ihre Gestaltung. Wenn du für ein anderes Projekt Violett mit Aptos und höchstens vier Aussagen möchtest, genügt dort `Stil = Studio, maximal 4 Punkte`.

Die Auswertung in GhostCursor ist lokal. Ob GhostCursor die gewählten Einstellungen bei späteren KI-Entwürfen mit dem Anbieter teilt, entscheidest du separat. Der Chat, in dem du die Zeile anforderst, bleibt beim jeweiligen Anbieter.

## Optional in Codex

Der Ordner [ghostcursor-profile](skills/ghostcursor-profile/SKILL.md) enthält einen neutralen Skill für dieselbe Aufgabe. Wenn der Skill in deiner Codex-Umgebung eingerichtet ist, kannst du ihn mit `$ghostcursor-profile` um eine Profilzeile bitten. Die Vorlage enthält keine persönlichen Einstellungen. GhostCursor führt den Skill nicht aus.

**Meine Codex-Skills prüfen** ist ein separater Weg. Dabei wertet GhostCursor die Namen und Beschreibungen aktivierter Skills aus. Nur explizite Vorgaben in passenden persönlichen Beschreibungen ergeben einen Vorschlag. Lokal installierte Skills können bei mehreren ChatGPT-Anmeldungen im selben Windows-Profil sichtbar sein. Prüfe daher jeden Vorschlag. Die bestätigte Auswahl wird bei erkannter ChatGPT-Identität pro Konto und Projekt auf diesem Gerät gespeichert.
