// Opt-in Windows field check. Synthesized files only, no microphone, playback,
// assistant, Office actions or external service. Requires Microsoft Hedda Desktop.
const assert = require("node:assert/strict");
const { execFileSync } = require("node:child_process");
const fs = require("node:fs");
const os = require("node:os");
const path = require("node:path");
const { WhisperServer } = require("../app/whisper");
const { transcribe, usePackagedWhisper } = require("../app/local-services");
const { slideDirection } = require("../app/ghost");

const samples = [
  ["Ghost, Folien hier.", 0],
  ["Ghost, Folien nach Folie zwei.", 2],
  ["Ghost, doch hinter Folie fünf.", 5],
  ["Ghost, Folien abbrechen.", -1],
  ["Ghost Cursor, Folien hier.", 0],
  ["Ghost Cursor, bitte die Folien nach Folie zwei einfügen.", 2],
  ["Ghost Cursor, doch hinter Folie fünf.", 5],
  ["Ghost Cursor, Folien abbrechen.", -1],
  ["Ich bearbeite gerade die Folien.", undefined],
  ["Zeig mir bitte Folie zwei.", undefined],
  ["Schreibe über Ghost Folien.", undefined],
  ["Öffne den Kalender.", undefined],
  ["Ghost, Word hier.", "word"],
  ["Ghost, Excel hier.", "excel"],
  ["Ghost, Vorschau abbrechen.", -1],
  ["Ghost, bitte in Word hier einfügen.", "word"],
  ["Ghost, zeig mir Auftrag zwei.", "job:2"],
  ["Ghost, lieber als E-Mail.", "mail"],
  ["Ghost, zeig mir den Bericht.", "report"],
  ["Ghost, stopp die Recherche.", "stop-search"],
  ["Ghost, zeig mir die Aufgaben.", "tasks"],
  ["Ghost, zeig mir die Tabelle.", "table"],
  ["Ghost, zeig mir den Bericht von Auftrag zwei.", "job:2:report"],
  ["Ghost, zeig mir die Mail aus Auftrag drei.", "job:3:mail"],
  ["Ghost, zeig mir die letzte Recherche.", "sources"],
  ["Ghost, nächster Auftrag.", "next-job"],
  ["Ghost, vorheriger Auftrag.", "previous-job"],
  ["Ghost, zeig mir für Auftrag vier die Folien.", "job:4:deck"],
  ["Ich brauche den Bericht von Auftrag zwei.", undefined],
  ["Zeig mir bitte die Mail aus Auftrag drei.", undefined],
  ["Die letzte Recherche bleibt unverändert.", undefined],
  ["Der nächste Auftrag kommt morgen.", undefined],
  ["Ghost, bitte die Tabelle in Excel hier einfügen.", "excel-table"],
  ["Ghost, Ziel parken.", "park"],
  ["Ghost, Ziel wieder anzeigen.", "resume"],
  ["Die Tabelle in Excel hier einfügen.", undefined],
  ["Ghost, zeig mir das Excel-Ziel von Auftrag zwei.", "job:2:target-excel"],
  ["Ghost, zeig mir das Word-Ziel von Auftrag eins.", "job:1:target-word"],
  ["Ghost, zeig mir das Ziel in PowerPoint.", "target-slides"],
  ["Ghost, bitte Excel-Ziel anzeigen.", "target-excel"],
  ["Ghost, zeig mir das Ziel in Excel.", "target-excel"],
  ["Ghost, zeig mir das Ziel in Word.", "target-word"],
  ["Ghost, zeig mir für Auftrag zwei das Ziel in Excel.", "job:2:target-excel"],
  ["Ghost, zeig mir das PowerPoint-Ziel.", "target-slides"],
  ["Das Excel-Ziel war schon vorgemerkt.", undefined],
  ["Word-Ziel anzeigen.", undefined],
  ["Zeig mir das Ziel in PowerPoint.", undefined],
  ["Zeig mir bitte das Excel-Ziel von Auftrag zwei.", undefined],
];

async function main() {
  assert.equal(process.platform, "win32");
  const server = new WhisperServer(
    path.resolve("dist/win-unpacked/resources/whisper"),
  );
  assert.ok(server.available(), "Build the portable application first");
  const folder = fs.mkdtempSync(path.join(os.tmpdir(), "ghost-speech-"));
  const file = (i) => path.join(folder, i + ".wav");
  try {
    execFileSync(
      "powershell.exe",
      [
        "-NoProfile",
        "-NonInteractive",
        "-Command",
        [
          "$ErrorActionPreference='Stop'",
          "Add-Type -AssemblyName System.Speech",
          "$s=[System.Speech.Synthesis.SpeechSynthesizer]::new()",
          "$s.SelectVoice('Microsoft Hedda Desktop')",
          "$format=[System.Speech.AudioFormat.SpeechAudioFormatInfo]::new(16000,[System.Speech.AudioFormat.AudioBitsPerSample]::Sixteen,[System.Speech.AudioFormat.AudioChannel]::Mono)",
          "$i=0",
          "foreach($text in (ConvertFrom-Json $env:GHOST_SAMPLES)){ $s.SetOutputToWaveFile([IO.Path]::Combine($env:GHOST_WAV,$i.ToString()+'.wav'),$format); $s.Speak($text); $s.SetOutputToNull(); $i++ }",
          "$s.Dispose()",
        ].join("; "),
      ],
      {
        windowsHide: true,
        env: {
          ...process.env,
          GHOST_SAMPLES: JSON.stringify(samples.map(([text]) => text)),
          GHOST_WAV: folder,
        },
      },
    );
    usePackagedWhisper(server, () => true);
    const scores = Array(samples.length / 4).fill(0);
    for (const [i, [, expected]] of samples.entries()) {
      const clip = fs.readFileSync(file(i)).toString("base64");
      const words = await transcribe(
        "data:audio/wav;base64," + clip,
        fetch,
        new AbortController().signal,
        "de",
      );
      const actual = slideDirection(words);
      console.log(i + 1, words, actual);
      if (actual === expected) scores[Math.floor(i / 4)]++;
      else if (actual !== undefined) throw Error("Unexpected direction");
    }
    console.log(
      "Ghost / Ghost Cursor / controls / text / jobs / drafts / navigation / controls / Office reviews / named targets / alternatives / controls (each of 4)",
      scores,
    );
    assert.deepEqual(scores, Array(12).fill(4));
  } finally {
    usePackagedWhisper(null);
    server.close();
    for (const i of samples.keys()) fs.rmSync(file(i), { force: true });
    fs.rmdirSync(folder);
  }
}
main().catch((e) => {
  console.error(e.message);
  process.exitCode = 1;
});
