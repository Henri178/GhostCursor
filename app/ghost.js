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
    [
      /\b(?:folienserie|foliensatz|mehrere folien|slide deck|storyboard)\b/i.test(
        question,
      )
        ? "Deck"
        : "Slides",
      /\b(?:präsentation|folien?|folienserie|foliensatz|slides?|powerpoint|presentation|storyboard)\b/i,
    ],
    [
      "Creative",
      /\b(?:designbriefing|design brief|gestaltungsvorgaben|farbpalette|moodboard)\b/i,
    ],
    [
      "Message",
      /\b(?:chatnachricht|kurznachricht|teams-nachricht|slack message|chat message)\b/i,
    ],
    [
      "Reply",
      /\b(?:antwortentwurf|antworten|antworte|(?:e-?)?mail|reply|outlook)\b/i,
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
  let shared = false;
  let useStyle = false;
  let profileKey,
    lookup = 0;
  let frame;
  let expiry;
  function forgetFrame() {
    clearTimeout(expiry);
    frame = undefined;
  }
  function remember(m) {
    forgetFrame();
    if (
      !shared ||
      !Number.isSafeInteger(m.id) ||
      m.id < 1 ||
      ![
        "Brief",
        "Slides",
        "Reply",
        "Tasks",
        "Notes",
        "Fix",
        "Polish",
        "Calendar",
      ].includes(m.goal)
    )
      return;
    frame = { id: m.id, goal: m.goal };
    expiry = setTimeout(forgetFrame, 45000);
    expiry.unref();
  }
  let version = 0;
  let last = -Infinity;
  function cancel() {
    pending?.abort();
    pending = null;
  }
  function reset() {
    forgetFrame();
    shared = useStyle = false;
    profileKey = undefined;
    lookup++;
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
    if (provider === "chatgpt" && options.profile) {
      const current = version;
      Promise.resolve()
        .then(() => options.profile(false))
        .catch(() => null)
        .then((account) => {
          if (version !== current || !child) return;
          profileKey = account?.key;
          publish({ kind: "identity", version, key: profileKey });
        });
    }
    publish({
      kind: "hello",
      ...(options.navigate ? { unified: true } : {}),
      resolving: provider === "chatgpt" && !!options.profile,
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
    if (m.kind === "navigate") {
      if (
        m.page === "assistant" ||
        m.page === "quit" ||
        (m.page === "settings" && !active)
      )
        options?.navigate?.(m.page);
      return;
    }
    if (
      m.kind === "skills" &&
      !active &&
      options.profile &&
      options.describe().provider === "chatgpt"
    ) {
      const check = ++lookup;
      const result = await Promise.resolve()
        .then(() => options.profile(true))
        .catch(() => null);
      if (check !== lookup || active || !child) return;
      if (!result) {
        publish({ kind: "skills", version, available: false });
        return;
      }
      if (result.key !== profileKey) {
        settings();
        return;
      }
      publish({
        kind: "skills",
        version,
        available: true,
        areas: result.areas,
        look: result.look,
        points: result.points,
        formal: result.formal,
      });
      return;
    }
    if (m.kind === "state") {
      lookup++;
      cancel();
      forgetFrame();
      active = m.enabled === true;
      analysis = active && m.analysis === true;
      shared = analysis && m.shared === true;
      useStyle = active && m.useStyle === true;
      return;
    }
    if (!active) return;
    if (m.kind === "context") return remember(m);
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
    if (
      m.frame !== undefined &&
      (!frame || m.frame !== frame.id || m.task !== frame.goal)
    )
      return reject();
    let style;
    if (m.style != null) {
      const { look, points, formal } = m.style;
      if (
        !useStyle ||
        !["Native", "Editorial", "Studio"].includes(look) ||
        ![3, 4, 5].includes(points) ||
        typeof formal !== "boolean"
      )
        return reject();
      style = { look, points, formal };
    }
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
      const expected = profileKey;
      if (
        connection.provider === "chatgpt" &&
        options.profile &&
        (!expected || !options.accountKey)
      ) {
        settings();
        return;
      }
      const result = await (options.generate ?? generate)(
        connection.provider === "chatgpt" && options.accountKey && expected
          ? {
              ...connection,
              matchesAccount(account) {
                if (options.accountKey(account) === expected) return true;
                if (pending === request) settings();
                return false;
              },
            }
          : connection,
        {
          task: m.task,
          text: m.text,
          ...(style ? { style } : {}),
        },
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
    async answer(text, question) {
      if (analysis && safe(text)) {
        const previous = frame;
        if (options.profile && options.describe().provider === "chatgpt") {
          const check = ++lookup;
          const current = await Promise.resolve()
            .then(() => options.profile(false))
            .catch(() => null);
          if (!analysis || check !== lookup || !child) return;
          if (!profileKey || current?.key !== profileKey) {
            settings();
            return;
          }
          // A new selection while resolving the account supersedes this answer.
          if (frame !== previous) return;
        }
        const intent = intentHint(question);
        // Only narrow follow-ups may borrow the active goal. The companion
        // must independently confirm topical overlap before using it.
        const carry =
          !intent &&
          frame &&
          typeof question === "string" &&
          /^(?:(?:bitte|mach|mache|formuliere|schreib[e]?|das|es|noch|etwas|etwas mehr|mal)\s+)*(?:kürzer|knapper|ausführlicher|präziser|formeller|lockerer|kürzen|shorter|more concise)[.!? ]*$/i.test(
            question.trim(),
          )
            ? frame.goal
            : undefined;
        publish({
          kind: "answer",
          version,
          text,
          intent,
          carry,
        });
        forgetFrame();
      }
    },
    status: () => (child ? "open" : exists(exe) ? "ready" : null),
    park: () => {
      if (!active && options?.navigate) send("park");
    },
    reveal: () => {
      if (options?.navigate) send("reveal");
    },
    pause: () => {
      forgetFrame();
      lookup++;
      shared = useStyle = false;
      active = analysis = false;
      cancel();
      send("pause");
    },
    close: () => {
      reset();
      send("close");
    },
    open() {
      if (child) {
        if (options?.navigate) send("reveal");
        return;
      }
      if (!exists(exe)) return;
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
