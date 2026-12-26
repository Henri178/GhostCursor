// Opt-in Windows acceptance run. Never send a user's open documents or notes.
// Use one pinned, public version of the project guide and the actual host.
const { execFileSync, spawn } = require("node:child_process");
const fs = require("node:fs");
const path = require("node:path");
const { once } = require("node:events");
const { ghostHost } = require("../app/ghost");
const identity = require("../app/ghost-profile");
const { generate } = require("../app/ghost-model");
const assert = require("node:assert/strict");

// Necessary checks only. The operator still verifies the meaning against
// the brief. Offline review must never start a second model request.
function review(out) {
  const letter = fs
    .readFileSync(path.join(out, "Ergebnis.txt"), "utf8")
    .replace(/\r\n?/g, "\n");
  const stats = JSON.parse(
    fs.readFileSync(path.join(out, "Abnahme.json"), "utf8"),
  );
  const checks = {
    foreground: stats.focused,
    clipboard: stats.sameClipboard,
    selection: stats.intact,
    document: stats.identical,
    versions: letter.includes("0.6.0-preview.2") && letter.includes("0.5.0"),
    setup:
      /Windows x64/i.test(letter) &&
      /\.NET 10 Desktop Runtime/i.test(letter) &&
      /unsigniert/i.test(letter),
    privacy:
      /Kundendaten/i.test(letter) &&
      /übertragen|übermittelt|Anbieter gesendet/i.test(letter),
    action: /Mit ChatGPT/i.test(letter) && /Im Hintergrund/i.test(letter),
    feedback:
      /App/i.test(letter) &&
      /Verhalten/i.test(letter) &&
      /Schritte/i.test(letter),
    delivery: /nicht.{0,15}vers[ae]|kein.{0,15}vers[ae]/i.test(letter),
    length: letter.length <= 1100,
  };
  console.log(JSON.stringify({ characters: letter.length, checks }));
  if (!Object.values(checks).every(Boolean)) process.exitCode = 2;
}

async function main() {
  if (
    process.argv[2] === "--review" &&
    /^word-[a-zA-Z0-9_-]+$/.test(process.argv[3] ?? "")
  ) {
    review(path.resolve("../work/field", process.argv[3]));
    return;
  }
  if (process.platform !== "win32" || process.argv[2] !== "--live-chatgpt")
    throw Error("Requires Windows and explicit --live-chatgpt approval");
  const directory = path.join(process.env.APPDATA, "Opensky");
  const config = JSON.parse(
    fs.readFileSync(path.join(directory, "preferences.json"), "utf8"),
  );
  assert.equal(config.provider, "chatgpt");
  const connection = { provider: "chatgpt", model: config.models?.chatgpt };
  require("../app/connector").useConnectorFolder(
    path.join(directory, "connector"),
  );
  const file = execFileSync(
    "git",
    ["show", "d299edc8c860d222134acaf2c1aa301d0bfb0dc5:ghost/ENTWICKLUNG.md"],
    { encoding: "utf8" },
  );
  const lines = file.split(/\r?\n/);
  const text = [
    "GhostCursor 0.6.0-preview.2 – interne Testeinladung für das Windows-Team",
    "Ziel ist eine kurze Mail an das Testteam in der ihr-Form. Bitte prüft, ob ihr beim Eintreffen eines parallelen KI-Entwurfs ohne Unterbrechung weiterschreiben könnt. Rückmeldung mit verwendeter App, beobachtetem Verhalten und reproduzierbaren Schritten. Keine echten Kundendaten, keine Mail versenden. Kein öffentlicher Release. Die Version 0.5.0 bleibt der öffentliche Download.",
    ...[4, 14, 15, 16, 17, 18, 24].map((i) => lines[i].replaceAll("**", "")),
  ].join("\n");
  assert(
    text.includes("Desktop Runtime") &&
      text.includes("eigenen") &&
      text.length < 4000,
  );
  fs.mkdirSync(path.resolve("../work/field"), { recursive: true });
  const out = fs.mkdtempSync(path.resolve("../work/field/word-"));
  fs.writeFileSync(path.join(out, "Projektbrief.txt"), text);
  const exe = path.resolve(
    "ghost/Tests/bin/Release/net10.0-windows/GhostChecks.exe",
  );
  let child;
  let calls = 0;
  let reason = "";
  const host = ghostHost(
    path.dirname(exe),
    () => {},
    (_program, _args, opts) => {
      child = spawn(exe, ["--field-mail", out], {
        ...opts,
        cwd: out,
        stdio: ["pipe", "pipe", "pipe"],
      });
      child.stdout.on("data", (chunk) => {
        const line = chunk.toString().split("\n")[0];
        if (/^(System\.|Microsoft\.)/.test(line))
          console.error(line.slice(0, 120));
      });
      child.stderr.on("data", (chunk) => {
        const line = chunk.toString().split("\n")[0];
        if (/^(System\.|Microsoft\.)/.test(line))
          console.error(line.slice(0, 120));
      });
      return child;
    },
    () => fs.existsSync(exe),
    {
      describe: () => connection,
      connect: () => connection,
      profile: () => identity.profile(out, false),
      accountKey: (account) => identity.namespace(out, account),
      generate: async (account, request, signal) => {
        assert.equal(request.task, "Reply");
        assert(request.text.replace(/\r\n?/g, "\n") === text);
        assert.equal(++calls, 1);
        console.log(
          "Verified public selection",
          text.length,
          "chars. Requesting the configured ChatGPT model.",
        );
        try {
          return await generate(account, request, signal);
        } catch (e) {
          reason = e.name;
          throw e;
        }
      },
    },
  );
  host.open();
  const timer = setTimeout(() => host.close(), 90000);
  try {
    const [code] = await once(child, "exit");
    console.log(
      "Run",
      path.basename(out),
      "requests",
      calls,
      "status",
      code,
      reason,
    );
    if (code !== 0 || calls !== 1) throw Error("Acceptance run failed");
    console.log(fs.readFileSync(path.join(out, "Abnahme.json"), "utf8"));
    review(out);
  } finally {
    clearTimeout(timer);
    host.close();
  }
}

main().catch((e) => {
  console.error(e.message.slice(0, 150));
  process.exitCode = 1;
});
