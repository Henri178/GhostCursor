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

function localJob(action) {
  return (
    typeof action === "string" &&
    /^(?:job:[1-9]\d{0,3}|(?:job:[1-9]\d{0,3}:)?(?:mail|report|deck|tasks|table|original|sources|stop-search|target-(?:word|excel|slides))|next-job|previous-job|park|resume)$/.test(
      action,
    )
  );
}

// Job numbers are stable within the session, even after an earlier job is
// deleted. Unrecognised combinations must never turn into provider requests.
function numberedJob(number, action) {
  const spoken = [
    "",
    "eins",
    "zwei",
    "drei",
    "vier",
    "fünf",
    "sechs",
    "sieben",
    "acht",
    "neun",
    "zehn",
    "elf",
    "zwölf",
  ];
  const id = /^[1-9]\d{0,3}$/.test(number)
    ? Number(number)
    : spoken.indexOf(number);
  if (id <= 0) return -2;
  const code = "job:" + id + (action ? ":" + action : "");
  return localJob(code) ? code : -2;
}

const existingOutputs = new Map([
  ["die mail", "mail"],
  ["die e-mail", "mail"],
  ["die email", "mail"],
  ["den bericht", "report"],
  ["die kurzfassung", "report"],
  ["die folien", "deck"],
  ["die aufgaben", "tasks"],
  ["die aufgabenliste", "tasks"],
  ["die tabelle", "table"],
  ["das original", "original"],
  ["die letzte recherche", "sources"],
  ["die fundstellen", "sources"],
  ["das word-ziel", "target-word"],
  ["das excel-ziel", "target-excel"],
  ["das powerpoint-ziel", "target-slides"],
]);

function showOutput(local) {
  const request = local.match(/^zeig(?:e)? mir (?:bitte )?(.+)$/u)?.[1];
  if (!request) return;
  if (existingOutputs.has(request)) return existingOutputs.get(request);
  const before = request.match(/^für auftrag (\S+) (.+)$/u);
  const after = request.match(/^(.+?) (?:aus|von|für) auftrag (\S+)$/u);
  if (before || after) {
    const [number, label] = before
      ? [before[1], before[2]]
      : [after[2], after[1]];
    const action = existingOutputs.get(label);
    return action ? numberedJob(number, action) : -2;
  }
  if (
    request.startsWith("für auftrag ") ||
    [...existingOutputs.keys()].some((label) => request.startsWith(label + " "))
  )
    return -2;
}

// Reserved local grammar. Zero means the currently displayed slide.
// Neither the transcript nor an instruction to commit crosses the pipe.
function slideDirection(text) {
  if (typeof text !== "string") return;
  const phrase = text
    .trim()
    .toLowerCase()
    .replace(/\s+/g, " ")
    .replace(
      /^göst[,.] (?=(?:bitte )?in (?:word|excel) hier einfügen[.!?]?$)/u,
      "ghost ",
    )
    .replace(/^ghost(?: ?cursor)? ?[,.:?–-] ?(?=[a-z])/u, "ghost ")
    .replace(/^ghost cursor /, "ghost ")
    .replace(
      /^(?:ghostkörse[?,.]|ghost cursor,) (?=(?:bitte |die )*folien?\b)/u,
      "ghost ",
    )
    .replace(/^ghost (word|excel), /u, "ghost $1 ")
    .replace(/^ghost (word|excel) here$/u, "ghost $1 hier")
    // Local German transcription can quote the wake word. Only accept this
    // variant for displaying an existing draft or job.
    .replace(
      /^["„“]?(?:güßt|göst)[!,.?]["“”]? (?=zeig(?:e)? mir (?:den bericht|die mail|die folien|auftrag )\b)/u,
      "ghost ",
    )
    .replace(
      /^ghost (?:körse|körzer)[,?] (?=(?:bitte |doch |die )*(?:folien?[, ]|hinter folie ))/u,
      "ghost ",
    )
    .replace(/\bhinterfolier?\b/u, "hinter folie")
    .replace(/\b(folien?), /u, "$1 ")
    .replace(/[.!?]+$/, "");
  const local = phrase
    .match(/^ghost(?:cursor)?[ ,]+(?:bitte )?(.+)$/u)?.[1]
    ?.replace(
      /\b(word|excel|power ?point)[ -]?ziel\b/u,
      (_, app) => app.replace(" ", "") + "-ziel",
    )
    .replace(/\bdas ziel in (word|excel|powerpoint)\b/u, "das $1-ziel");
  if (local) {
    const show = local.match(
      /^(word|excel|powerpoint)-ziel (?:wieder )?anzeigen$/u,
    );
    if (show) return existingOutputs.get("das " + show[1] + "-ziel");
    const grid = local.match(
      /^(?:doch )?(?:(?:die )?tabelle in excel|excel[- ]bereich)\b(.*)$/u,
    );
    if (grid)
      return /^ (?:hier(?: einfügen)?|prüfen|vormerken|einfügen)$/u.test(
        grid[1],
      )
        ? "excel-table"
        : -2;
    if (/^auftrag (?:stoppen|abbrechen|verwerfen)$/.test(local)) return -1;
    const job = local.match(
      /^(?:(?:zeig(?:e)? mir|wechsle zu) )?auftrag (\S+)$/u,
    );
    if (job) return numberedJob(job[1]);
    const selected = showOutput(local);
    if (selected !== undefined) return selected;
    if (
      /\b(?:word|excel|powerpoint)-ziel\b|^zeig(?:e)? mir (?:bitte )?das ziel\b/u.test(
        local,
      )
    )
      return -2;
    if (
      /^(?:nächster? auftrag|(?:weiter|wechsle) zum nächsten auftrag)$/u.test(
        local,
      )
    )
      return "next-job";
    if (
      /^(?:vorheriger? auftrag|(?:zurück|wechsle) zum vorherigen auftrag)$/u.test(
        local,
      )
    )
      return "previous-job";
    const stop = local.match(
      /^stopp(?:e)? die recherche (?:für|von|in) auftrag (\S+)$/u,
    );
    if (stop) return numberedJob(stop[1], "stop-search");
    if (
      /^(?:(?:nächster?|vorheriger?) auftrag|(?:weiter|zurück|wechsle) zum (?:nächsten|vorherigen) auftrag)/u.test(
        local,
      )
    )
      return -2;
    if (/^(?:doch )?lieber als (?:e-?)?mail$/.test(local)) return "mail";
    if (/^(?:doch )?lieber als bericht$/.test(local)) return "report";
    if (/^(?:doch )?lieber als folien$/.test(local)) return "deck";
    if (
      /^(?:stopp(?:e)? die recherche|recherche (?:stoppen|abbrechen))$/.test(
        local,
      )
    )
      return "stop-search";
    if (local === "ziel parken" || local === "zielparken") return "park";
    if (local === "ziel wieder anzeigen") return "resume";
    if (
      /^(?:zeig(?:e)? mir (?:auftrag|den bericht|die (?:mail|folien))|wechsle zu auftrag|(?:doch )?lieber als|stopp(?:e)? die recherche|recherche|ziel|auftrag \d|auftrag (?:eins|zwei|drei|vier))/.test(
        local,
      )
    )
      return -2;
  }
  const target = phrase.match(
    /^ghost(?:cursor)?[ ,]+(?:(?:doch|bitte|den|meinen|bericht|text) )*(?:in |nach |für )?(word|excel)(?: (.*))?$/u,
  );
  if (target) {
    if (/^(?:abbrechen|verwerfen|stoppen)$/.test(target[2])) return -1;
    return /^(?:hier|dort|hier einfügen|vormerken|prüfen|einfügen)$/.test(
      target[2],
    )
      ? target[1]
      : -2;
  }
  if (
    /^ghost (?:einfügen|vorschau|auftrag) (?:stoppen|abbrechen|verwerfen)$/.test(
      phrase,
    )
  )
    return -1;
  if (
    !/^ghost(?:cursor)?[ ,]+(?:bitte |doch |die |meine )*(?:folien?\b|(?:nach|hinter) folie\b)/u.test(
      phrase,
    )
  )
    return;
  const command = phrase.replace(
    /^ghost(?:cursor)?[ ,]+(?:(?:doch|bitte|die|meine) )*/u,
    "",
  );
  if (/^folien? (?:abbrechen|verwerfen|stoppen)$/.test(command)) return -1;
  if (/^folien? hier(?: einfügen)?$/.test(command)) return 0;
  const match = command.match(
    /^(?:folien? )?(?:nach|hinter) folie ([a-zäöü]+|[1-9]\d{0,3})(?: einfügen)?$/u,
  );
  if (!match) return -2;
  if (/^\d/.test(match[1])) return Number(match[1]);
  const value = [
    "",
    "eins",
    "zwei",
    "drei",
    "vier",
    "fünf",
    "sechs",
    "sieben",
    "acht",
    "neun",
    "zehn",
    "elf",
    "zwölf",
    "dreizehn",
    "vierzehn",
    "fünfzehn",
    "sechzehn",
    "siebzehn",
    "achtzehn",
    "neunzehn",
    "zwanzig",
  ].indexOf(match[1]);
  return value > 0 ? value : -2;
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
  // A pinned draft has its own cancellation scope. Changing the foreground
  // selection cancels only the transient draft. Session boundaries stop both.
  const slots = [
    { pending: null, last: -Infinity },
    { pending: null, last: -Infinity },
  ];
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
  function cancel(slot) {
    for (const target of slot ? [slot] : slots) {
      target.pending?.abort();
      target.pending = null;
    }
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
    const parallel = m.parallel === true;
    const slot = slots[parallel ? 1 : 0];
    if (m.kind === "cancel") {
      cancel(slot);
      return;
    }
    if (m.kind !== "draft" || !Number.isSafeInteger(m.id)) return;
    const id = m.id;
    const scope = parallel ? { parallel: true } : {};
    const reject = () => publish({ kind: "failed", version, id, ...scope });
    if (
      !safe(m.text) ||
      typeof m.task !== "string" ||
      performance.now() - slot.last < 2500 ||
      (parallel &&
        (slot.pending ||
          m.frame !== undefined ||
          !["Brief", "Reply", "Slides", "Tasks", "Fix", "Notes"].includes(
            m.task,
          )))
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
    cancel(slot);
    const request = new AbortController();
    slot.pending = request;
    slot.last = performance.now();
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
                if (slot.pending === request) settings();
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
      if (slot.pending !== request) return;
      if (signal.aborted || !safe(result.text)) return reject();
      publish({
        kind: "result",
        ...scope,
        version,
        id,
        text: result.text,
        model: result.model,
      });
    } catch {
      if (slot.pending === request) reject();
    } finally {
      if (slot.pending === request) slot.pending = null;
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
    job(action) {
      if (!active || !child?.stdin.writable || !localJob(action)) return false;
      publish({ kind: "job", version, action });
      return true;
    },
    textReview(target) {
      if (
        !active ||
        !child?.stdin.writable ||
        !["word", "excel", "excel-table"].includes(target)
      )
        return false;
      publish({ kind: "textReview", version, target });
      return true;
    },
    slides(index, activeOnly = false) {
      if (
        !active ||
        !child?.stdin.writable ||
        typeof activeOnly !== "boolean" ||
        (activeOnly && index !== -1) ||
        !Number.isInteger(index) ||
        index < -1 ||
        index > 9999
      )
        return false;
      publish({
        kind: "slideReview",
        version,
        index,
        ...(activeOnly && { activeOnly }),
      });
      return true;
    },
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

module.exports = { ghostHost, slideDirection };
