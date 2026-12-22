const { spawn } = require("node:child_process");
const { existsSync } = require("node:fs");
const path = require("node:path");

// Private inherited pipes. Keys and provider settings stay in Opensky.
const { createInterface } = require("node:readline");
const { safe, generate, supported } = require("./ghost-model");
// Distill one explicit goal within Opensky. Neither the question nor
// arbitrary model fields cross the pipe as metadata.
function intentHint(question) {
  if (typeof question !== "string" || question.length > 4000) return;
  const matches = [
    ["Slides", /\b(?:präsentation|folien?|slides?|powerpoint|presentation)\b/i],
    [
      "Reply",
      /\b(?:antwortentwurf|antworten|antworte|e-?mail|reply|outlook)\b/i,
    ],
    [
      "Tasks",
      /\b(?:aufgaben(?:liste)?|checklist[e]?|to-?dos?|action items?)\b/i,
    ],
    ["Brief", /\b(?:kurzfassung|zusammenfass\w*|summary|summari[sz]e)\b/i],
    ["Fix", /\b(?:debug\w*|fehlermeldung|fehleranalyse|traceback)\b/i],
    ["Calendar", /\b(?:termin|kalender|calendar|appointment)\b/i],
  ].filter(([, pattern]) => pattern.test(question));
  if (matches.length === 1) return matches[0][0];
}

function ghostHost(
  root,
  refresh,
  launch = spawn,
  exists = existsSync,
  options,
) {
  const exe = path.join(root, "GhostCursor.exe");
  let child;
  let active = false;
  let analysis = false;
  let pending;
  let version = 0;
  let last = -Infinity;
  function cancel() {
    pending?.abort();
    pending = null;
  }
  function reset() {
    cancel();
    active = analysis = false;
    version++;
  }
  function send(message) {
    if (child?.stdin.writable) child.stdin.write(message + "\n");
  }
  function publish(data) {
    send(JSON.stringify(data));
  }
  function settings() {
    if (!child || !options) return;
    reset();
    const { provider, model } = options.describe();
    publish({
      kind: "hello",
      version,
      pid: process.pid,
      service: supported(provider)
        ? provider === "chatgpt"
          ? "ChatGPT"
          : provider
        : "",
      model: typeof model === "string" ? model.slice(0, 80) : "",
    });
  }
  async function receive(line) {
    if (line.length > 30000) return;
    let m;
    try {
      m = JSON.parse(line);
    } catch {
      return;
    }
    if (m?.version !== version) return;
    if (m.kind === "state") {
      cancel();
      active = m.enabled === true;
      analysis = active && m.analysis === true;
      return;
    }
    if (!active) return;
    if (m.kind === "cancel") {
      cancel();
      return;
    }
    if (m.kind !== "draft" || !Number.isSafeInteger(m.id)) return;
    const id = m.id;
    const reject = () => publish({ kind: "failed", version, id });
    if (
      !safe(m.text) ||
      typeof m.task !== "string" ||
      performance.now() - last < 2500
    )
      return reject();
    cancel();
    const request = new AbortController();
    pending = request;
    last = performance.now();
    const signal = AbortSignal.any([
      request.signal,
      AbortSignal.timeout(45000),
    ]);
    try {
      const connection = options.connect();
      if (!connection || !supported(connection.provider))
        throw Error("unavailable");
      const result = await (options.generate ?? generate)(
        connection,
        { task: m.task, text: m.text },
        signal,
      );
      if (pending !== request) return;
      if (signal.aborted || !safe(result.text)) return reject();
      publish({
        kind: "result",
        version,
        id,
        text: result.text,
        model: result.model,
      });
    } catch {
      if (pending === request) reject();
    } finally {
      if (pending === request) pending = null;
    }
  }
  return {
    settings,
    answer(text, question) {
      if (analysis && safe(text))
        publish({
          kind: "answer",
          version,
          text,
          intent: intentHint(question),
        });
    },
    status: () => (child ? "open" : exists(exe) ? "ready" : null),
    pause: () => {
      active = analysis = false;
      cancel();
      send("pause");
    },
    close: () => {
      reset();
      send("close");
    },
    open() {
      if (child || !exists(exe)) return;
      const env = {};
      for (const key of [
        "SystemRoot",
        "TEMP",
        "TMP",
        "USERPROFILE",
        "APPDATA",
        "LOCALAPPDATA",
        "ProgramFiles",
        "ProgramFiles(x86)",
        "ProgramData",
        "DOTNET_ROOT",
      ]) {
        if (process.env[key]) env[key] = process.env[key];
      }
      const launched = launch(exe, ["--opensky"], {
        cwd: root,
        env,
        stdio: ["pipe", options ? "pipe" : "ignore", "ignore"],
        shell: false,
      });
      child = launched;
      if (options) {
        const lines = createInterface({ input: launched.stdout });
        lines.on("line", (line) => {
          if (child === launched) void receive(line);
        });
        settings();
      }
      const forget = () => {
        if (child !== launched) return;
        reset();
        child = null;
        refresh();
      };
      launched.stdin.on("error", () => {});
      launched.once("error", forget);
      launched.once("exit", forget);
      refresh();
    },
  };
}

module.exports = { ghostHost };
