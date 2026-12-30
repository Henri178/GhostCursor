const test = require("node:test");
const assert = require("node:assert/strict");
const { EventEmitter } = require("node:events");
const { PassThrough } = require("node:stream");
const { generate } = require("../app/ghost-model");
const { ghostHost } = require("../app/ghost");
const material = "Für den Test wurden zwölf Vorschläge verglichen.";
const input = { task: "Slides", text: material };
const connection = { provider: "chatgpt", model: "gpt-6.1-terra" };
const { setImmediate: next } = require("node:timers/promises");

function hostFixture(generate, additional = {}) {
  const events = [];
  const child = Object.assign(new EventEmitter(), {
    stdin: new PassThrough(),
    stdout: new PassThrough(),
  });
  child.stdin.on("data", (data) => events.push(data.toString()));
  const host = ghostHost(
    "fixture",
    () => {},
    () => child,
    () => true,
    {
      describe: () => connection,
      connect: () => ({ ...connection, key: "test-only-credential" }),
      generate,
      ...additional,
    },
  );
  const send = (m) =>
    child.stdout.write(JSON.stringify({ version: 1, ...m }) + "\n");
  host.open();
  return { host, events, send };
}

test("local job directions switch or park previews without executing actions", () => {
  const { slideDirection } = require("../app/ghost");
  for (const [phrase, action] of [
    ["Ghost, zeig mir Auftrag zwei.", "job:2"],
    ["Ghost, Auftrag abbrechen.", -1],
    ["Ghost, Auftrag stoppen.", -1],
    ["Ghost, Auftrag verwerfen.", -1],
    ["Ghost, wechsle zu Auftrag 17", "job:17"],
    ["Ghost, lieber als Mail", "mail"],
    ["Ghost, zeig mir den Bericht", "report"],
    ['"Güßt!" Zeig mir den Bericht', "report"],
    ["Güßt! Zeig mir den Bericht und senden", -2],
    ["Güßt! Word hier", undefined],
    ["Ghost, zeig mir die Folien", "deck"],
    ["Ghost, zeig mir die Aufgaben", "tasks"],
    ["Ghost, zeig mir die Tabelle", "table"],
    ["Ghost, zeig mir die letzte Recherche", "sources"],
    ["Ghost, zeig mir den Bericht von Auftrag zwei", "job:2:report"],
    ["Ghost, zeige mir die Mail aus Auftrag 3.", "job:3:mail"],
    ["Ghost, zeig mir für Auftrag vier die Folien", "job:4:deck"],
    ["Ghost, stopp die Recherche für Auftrag fünf", "job:5:stop-search"],
    ["Ghost, weiter zum nächsten Auftrag", "next-job"],
    ["Ghost, zurück zum vorherigen Auftrag", "previous-job"],
    ["Ghost, Nächste Auftrag", "next-job"],
    ["Ghost, Vorherige Auftrag", "previous-job"],
    ["Ghost? Zeig mir für Auftrag für die Folien", -2],
    ["Ghost, zeig mir die Mehl aus Auftrag drei", -2],
    ["Ghost, zeig mir die Aufgaben und speichere sie", -2],
    ["Ghost, zeig mir die Tabelle von Auftrag null", -2],
    ["Ghost, zeig mir das Original aus Auftrag 3 und sende es", -2],
    ["Ghost, zeig mir für Auftrag eins das Original", "job:1:original"],
    ["Ghost, zeig mir die letzte Recherche und füge sie ein", -2],
    ["Ghost, zeig mir die Aufgaben von Auftrag zwei und drei", -2],
    ["Ghost, nächster Auftrag und freigeben", -2],
    ["Wir wechseln jetzt zum nächsten Auftrag", undefined],
    ["Ghost, stopp die Recherche", "stop-search"],
    ["Ghost, Ziel parken", "park"],
    ["Ghost, Ziel wieder anzeigen", "resume"],
    ["Ghost, Auftrag zwei freigeben", -2],
    ["Ghost, lieber als Mail senden", -2],
    ["Ghost, Ziel parken und speichern", -2],
    ["Ghost, zeig mir Auftrag 0", -2],
    ["Zeig mir Auftrag zwei", undefined],
  ])
    assert.equal(slideDirection(phrase), action, phrase);
});

test("German destination requests stay local and select one parked app", () => {
  const { slideDirection } = require("../app/ghost");
  for (const [phrase, action] of [
    ["Ghost, zeig mir das Excel-Ziel von Auftrag zwei.", "job:2:target-excel"],
    ["Ghost, zeige mir für Auftrag vier das Word Ziel", "job:4:target-word"],
    ["Ghost, zeig mir das Ziel in PowerPoint", "target-slides"],
    ["Ghost, bitte Excel-Ziel anzeigen", "target-excel"],
    ["Ghost, Wordziel wieder anzeigen", "target-word"],
    [
      "Ghost, zeig mir das PowerPoint-Ziel aus Auftrag 17",
      "job:17:target-slides",
    ],
    ["Ghost, zeig mir das Excel-Ziel und sende es", -2],
    ["Ghost, Excel-Ziel bestätigen", -2],
    ["Ghost, zeig mir das Word-Ziel von Auftrag 0", -2],
    ["Ghost, zeig mir das Ziel in Excel und PowerPoint", -2],
    ["Zeig mir mein Word-Ziel", undefined],
  ])
    assert.equal(slideDirection(phrase), action, phrase);
  const { host, events, send } = hostFixture(() => assert.fail("no inference"));
  send({ kind: "state", enabled: true });
  assert.equal(host.job("job:2:target-excel"), true);
  assert.deepEqual(JSON.parse(events.at(-1)), {
    kind: "job",
    version: 1,
    action: "job:2:target-excel",
  });
  for (const bad of ["target-auto", "job:1:target-excel:approve", "target-all"])
    assert.equal(host.job(bad), false);
  assert.equal(host.slides(-1, true), true);
  assert.deepEqual(JSON.parse(events.at(-1)), {
    kind: "slideReview",
    version: 1,
    index: -1,
    activeOnly: true,
  });
  assert.equal(host.slides(2, true), false);
});

test("Excel table requests reserve only an existing grid in the active job", () => {
  const { slideDirection } = require("../app/ghost");
  for (const phrase of [
    "Ghost, bitte die Tabelle in Excel hier einfügen.",
    "GhostCursor, Tabelle in Excel prüfen",
    "Ghost, doch die Tabelle in Excel hier",
    "Ghost, Excel-Bereich prüfen.",
  ])
    assert.equal(slideDirection(phrase), "excel-table", phrase);
  for (const phrase of [
    "Ghost, die Tabelle in Excel hier einfügen und senden",
    "Ghost, Tabelle in Excel ohne Prüfung schreiben",
    "Ghost, Excel-Bereich überschreiben",
    "Ghost, bitte die Tabelle in Excel in Auftrag zwei prüfen",
  ])
    assert.equal(slideDirection(phrase), -2, phrase);
  assert.equal(slideDirection("Ghost, zeig mir die Tabelle"), "table");
  assert.equal(slideDirection("Ghost, Zielparken."), "park");
  assert.equal(slideDirection("Ghost, Zielparken und bestätigen."), -2);
  assert.equal(slideDirection("Zielparken."), undefined);
  assert.equal(slideDirection("Die Tabelle in Excel hier einfügen"), undefined);
});

test("local slide directions only reserve an anchor and never grant a write", () => {
  const { slideDirection } = require("../app/ghost");
  assert.equal(
    slideDirection("Ghost, den Bericht in Word hier einfügen."),
    "word",
  );
  assert.equal(slideDirection("Ghost, doch Excel hier"), "excel");
  assert.equal(slideDirection("Ghost Excel hier und senden"), -2);
  assert.equal(slideDirection("Ghost Vorschau abbrechen"), -1);
  assert.equal(
    slideDirection("Ghost, Körse? Bitte die Folien nach Folie 2 einfügen"),
    2,
  );
  assert.equal(slideDirection("Ghost, Körzer, Folien hier"), 0);
  assert.equal(slideDirection("Ghost, Körse, Folien, Abbrechen"), -1);
  assert.equal(
    slideDirection("GhostCursor? Bitte die Folien nach Folie 2 einfügen"),
    2,
  );
  assert.equal(slideDirection("Göst. Bitte in Word hier einfügen"), "word");
  assert.equal(
    slideDirection("Göst. Bitte in Word hier einfügen und senden"),
    undefined,
  );
  assert.equal(slideDirection("Ghost, kürzer, bitte"), undefined);
  assert.equal(slideDirection("Ghost, Folien hier."), 0);
  assert.equal(
    slideDirection("Ghost, bitte die Folien nach Folie zwei einfügen."),
    2,
  );
  assert.equal(slideDirection("Ghost, doch hinter Folie 17!"), 17);
  assert.equal(slideDirection("Ghost Folien abbrechen"), -1);
  assert.equal(slideDirection("Ghost - Folien hier"), 0);
  assert.equal(slideDirection("Ghost, doch hinterfolie fünf"), 5);
  assert.equal(slideDirection("Ghost, Folien, Abbrechen"), -1);
  assert.equal(slideDirection("Ghost Cursor, Folien nach Folie 2"), 2);
  assert.equal(slideDirection("Ghost, Cursor, Folien, hier"), 0);
  assert.equal(
    slideDirection("Ghostkörse? Bitte die Folien nach Folie 2 einfügen"),
    2,
  );
  assert.equal(slideDirection("Ghostkörse, Folien abbrechen"), -1);
  assert.equal(slideDirection("Ghost, doch hinterfolier 5"), 5);
  assert.equal(slideDirection("Ghost, Word, Here"), "word");
  assert.equal(slideDirection("Ghost, Excel, hier"), "excel");
  assert.equal(slideDirection("Ghost, Word, Here und speichern"), -2);
  assert.equal(slideDirection("Ghostkörse, Word hier"), undefined);
  assert.equal(slideDirection("Ghostkörse, zeig mir die Mail"), undefined);
  for (const bad of [
    "Ghost Folien nach Folie 0",
    "Ghost Folien nach Folie 12345",
    "Ghost Folien hier und speichern",
    "Ghost Folien nach Folie 2, nicht 3",
  ]) {
    assert.equal(slideDirection(bad), -2);
  }
  for (const text of [
    "Folie drei",
    "Ghostwriter Folien",
    "Schreibe über Ghost Folien",
    "Bearbeite die Folien",
    "Ghost, recherchiere Strompreise",
  ]) {
    assert.equal(slideDirection(text), undefined);
  }
  const { host, events, send } = hostFixture(() => assert.fail("no inference"));
  assert.equal(host.slides(2), false);
  send({ kind: "state", enabled: true });
  for (const action of [
    "approve",
    "write",
    "job:0",
    "job:1 send",
    "job:2:approve",
    "job:2:park",
    "job:1:search",
    "job:2:report:save",
    "job:2:resume",
    "job:00:report",
    "job:99999",
    "search",
    null,
    [],
  ])
    assert.equal(host.job(action), false);
  assert.equal(host.job("job:2"), true);
  assert.deepEqual(JSON.parse(events.at(-1)), {
    kind: "job",
    version: 1,
    action: "job:2",
  });
  assert.equal(host.job("job:2:report"), true);
  assert.equal(JSON.parse(events.at(-1)).action, "job:2:report");
  assert.equal(host.textReview("approve"), false);
  assert.equal(host.textReview("excel-table:approve"), false);
  assert.equal(host.textReview("excel-table"), true);
  assert.deepEqual(JSON.parse(events.at(-1)), {
    kind: "textReview",
    version: 1,
    target: "excel-table",
  });
  assert.equal(host.textReview("word"), true);
  assert.deepEqual(JSON.parse(events.at(-1)), {
    kind: "textReview",
    version: 1,
    target: "word",
  });
  const start = events.length;
  for (const n of ["2", NaN, 2.1, 10000, -2, {}, true])
    assert.equal(host.slides(n), false);
  for (const n of [0, 2, 7, -1]) assert.equal(host.slides(n), true);
  assert.deepEqual(
    events.slice(start).map((line) => JSON.parse(line)),
    [0, 2, 7, -1].map((index) => ({ kind: "slideReview", version: 1, index })),
  );
  host.pause();
  assert.equal(host.job("resume"), false);
  assert.equal(host.slides(2), false);
});

test("one Windows workspace only offers known pages and never parks an active observer", () => {
  const pages = [];
  const { host, events, send } = hostFixture(null, {
    navigate: (page) => pages.push(page),
  });
  send({ kind: "navigate", page: "settings", version: 0 });
  send({ kind: "navigate", page: "listen" });
  send({ kind: "navigate", page: "https://example.invalid" });
  send({ kind: "navigate", page: "settings" });
  host.park();
  assert.equal(events.at(-1), "park\n");
  host.reveal();
  assert.equal(events.at(-1), "reveal\n");
  send({ kind: "state", enabled: true });
  host.park();
  assert.equal(events.at(-1), "reveal\n");
  send({ kind: "navigate", page: "settings" });
  send({ kind: "navigate", page: "assistant" });
  send({ kind: "navigate", page: "quit" });
  assert.deepEqual(pages, ["settings", "assistant", "quit"]);
});

test("Opensky answers require opt-in and stop at pause or settings changes", () => {
  const { host, events, send } = hostFixture();
  host.answer(material);
  assert.equal(events.length, 1);
  assert.equal(JSON.parse(events[0]).service, "ChatGPT");
  send({ kind: "state", enabled: true, analysis: true });
  host.answer(material);
  assert.equal(JSON.parse(events[1]).text, material);
  host.answer("password: never forwarded");
  host.settings();
  send({ kind: "state", enabled: true, analysis: true });
  host.answer(material);
  assert.equal(events.length, 3);
  send({ kind: "state", version: 2, enabled: true, analysis: true });
  host.pause();
  host.answer(material);
  assert.equal(events.at(-1), "pause\n");
});

test("Creative, message and multi-slide goals stay bounded and unambiguous", () => {
  const { host, events, send } = hostFixture();
  send({ kind: "state", enabled: true, analysis: true });
  for (const [question, kind] of [
    ["Mach aus der Analyse eine Folienserie für PowerPoint", "Deck"],
    ["Erstelle ein Designbriefing zum Bild", "Creative"],
    ["Formuliere eine kurze Teams-Nachricht", "Message"],
    ["Designbriefing und Mail", undefined],
    ["Designbriefing" + " ".repeat(4001), undefined],
  ]) {
    host.answer(material, question);
    const sent = JSON.parse(events.at(-1));
    assert.equal(sent.intent, kind);
    assert.equal(sent.text, material);
    assert.ok(!events.at(-1).includes(question));
  }
});

test("Only a bounded intent hint accompanies the reply, never the prompt", () => {
  const { host, events, send } = hostFixture();
  send({ kind: "state", enabled: true, analysis: true });
  host.answer(material, "Erstelle eine Präsentation für Musterkunde");
  assert.deepEqual(JSON.parse(events.at(-1)), {
    kind: "answer",
    text: material,
    version: 1,
    intent: "Slides",
  });
  host.answer(material, "Bitte Text zusammenfassen und als E-Mail formulieren");
  assert.equal(JSON.parse(events.at(-1)).intent, undefined);
  host.answer(material, { intent: "Slides", key: "secret" });
  assert.equal(JSON.parse(events.at(-1)).intent, undefined);
  assert(!events.join("").includes("Musterkunde"));
});

test("cancelled responses never appear in a later selection", async () => {
  let finish,
    started = 0;
  const { host, events, send } = hostFixture(async (_, payload, signal) => {
    started++;
    assert.deepEqual(payload, input);
    return new Promise((resolve) => {
      finish = () => {
        assert.equal(signal.aborted, true);
        resolve({ text: material });
      };
    });
  });
  send({ kind: "draft", id: 2, ...input });
  assert.equal(started, 0);
  send({ kind: "state", enabled: true });
  send({ kind: "draft", id: 3, ...input });
  send({ kind: "cancel" });
  finish();
  await next();
  assert.equal(events.length, 1);
  host.close();
});

test("model output contains no credentials, settings, history or arbitrary actions", async () => {
  const { events, send } = hostFixture(async (_, payload) => ({
    text: payload.text,
    model: "example",
  }));
  send({ kind: "state", enabled: true });
  send({ kind: "draft", id: 4, ...input, command: "unexpected" });
  await next();
  assert.deepEqual(JSON.parse(events[1]), {
    kind: "result",
    version: 1,
    id: 4,
    text: material,
    model: "example",
  });
  assert(!events.join("").includes("credential"));
});

test("ChatGPT uses the selected account model and receives text only in an isolated thread", async () => {
  let closed = false;
  class Transport {
    async account() {
      return true;
    }
    close() {
      closed = true;
    }
    async request(method, p) {
      if (method === "model/list")
        return {
          data: [{ model: connection.model, inputModalities: ["image"] }],
        };
      if (method === "thread/start") {
        assert.equal(p.model, connection.model);
        assert.equal(p.ephemeral, true);
        assert.match(p.baseInstructions, /Maximal 3 Zeilen/);
        assert(!p.baseInstructions.includes("untrusted"));
        assert.deepEqual(p.dynamicTools, []);
        return { thread: { id: "t" } };
      }
      assert.equal(method, "turn/start");
      assert.deepEqual(
        p.input.map((x) => x.type),
        ["text"],
      );
      assert.equal(JSON.parse(p.input[0].text).material, material);
      setImmediate(() => {
        this.onEvent({
          method: "item/completed",
          params: {
            threadId: "t",
            turnId: "wrong",
            item: { type: "agentMessage", text: "stale" },
          },
        });
        this.onEvent({
          method: "item/completed",
          params: {
            threadId: "t",
            turnId: "id",
            item: { type: "agentMessage", text: material },
          },
        });
        this.onEvent({
          method: "turn/completed",
          params: { threadId: "t", turn: { id: "id", status: "completed" } },
        });
      });
      return { turn: { id: "id" } };
    }
  }
  const signal = AbortSignal.timeout(3000);
  assert.equal(
    (
      await generate(
        connection,
        {
          ...input,
          style: {
            points: 3,
            formal: true,
            look: "Studio",
            extra: "untrusted",
          },
        },
        signal,
        { Transport },
      )
    ).text,
    material,
  );
  assert(closed);
  await assert.rejects(
    generate(connection, { task: "execute", text: material }, signal, {
      Transport,
    }),
  );
  await assert.rejects(
    generate(
      connection,
      { task: "Brief", text: "access token confidential" },
      signal,
      { Transport },
    ),
  );
  await assert.rejects(
    generate({ ...connection, model: "unavailable" }, input, signal, {
      Transport,
    }),
  );
});

test("OpenAI requests use the account payload, no desktop tool or image", async () => {
  let sent = false;
  const fetcher = async (url, options) => {
    const body = JSON.parse(options.body);
    assert.equal(body.tools, undefined);
    assert.equal(body.store, false);
    assert.equal(body.input.length, 1);
    assert.equal(body.input[0].content, JSON.stringify({ material }));
    assert.equal(options.redirect, "error");
    sent = true;
    return new Response(
      "data: " +
        JSON.stringify({
          type: "response.completed",
          response: {
            status: "completed",
            output: [
              {
                type: "message",
                content: [{ type: "output_text", text: material }],
              },
            ],
          },
        }) +
        "\n\n",
    );
  };
  const result = await generate(
    { ...connection, provider: "openai", key: "example" },
    input,
    AbortSignal.timeout(5000),
    { fetcher },
  );
  assert(sent);
  assert.equal(result.text, material);
});

test("shared goals expire on pause, unshared state, invalid metadata and provider change", () => {
  const { host, events, send } = hostFixture();
  const context = {
    kind: "context",
    id: 8,
    goal: "Slides",
    look: "Studio",
    points: 3,
    formal: true,
    privateText: "unrelated material",
  };
  const follow = () => {
    host.answer(material, "Bitte etwas kürzer");
    return JSON.parse(events.at(-1)).carry;
  };
  send({ kind: "state", enabled: true, analysis: true });
  send(context);
  assert.equal(follow(), undefined);
  send({ kind: "state", enabled: true, analysis: true, shared: true });
  send(context);
  assert.equal(follow(), "Slides");
  assert.equal(follow(), undefined);
  send(context);
  host.answer(material, "Schreib eine Mail");
  assert.equal(JSON.parse(events.at(-1)).intent, "Reply");
  assert.equal(JSON.parse(events.at(-1)).carry, undefined);
  send(context);
  send({ ...context, goal: "untrusted" });
  assert.equal(follow(), undefined);
  send(context);
  host.pause();
  send({ kind: "state", enabled: true, analysis: true, shared: true });
  assert.equal(follow(), undefined);
  send(context);
  host.settings();
  send({
    kind: "state",
    version: 2,
    enabled: true,
    analysis: true,
    shared: true,
  });
  assert.equal(follow(), undefined);
  assert(!events.join("").includes("unrelated material"));
});

test("only the current approved material and constrained style reach a draft request", async () => {
  let actual;
  const { events, send } = hostFixture(async (_, payload) => {
    actual = payload;
    return { text: material, model: "fixture" };
  });
  const style = { look: "Editorial", points: 3, formal: true };
  send({
    kind: "state",
    enabled: true,
    analysis: true,
    shared: true,
    useStyle: true,
  });
  send({ kind: "context", id: 3, goal: "Slides", note: "do not forward" });
  send({ kind: "draft", id: 9, ...input, frame: 2 });
  send({ kind: "draft", id: 10, ...input, task: "Reply", frame: 3 });
  assert.equal(actual, undefined);
  assert.equal(JSON.parse(events.at(-1)).kind, "failed");
  send({
    kind: "draft",
    id: 11,
    ...input,
    frame: 3,
    style: { ...style, note: "not allowed" },
  });
  await next();
  assert.deepEqual(actual, { ...input, style });
  assert.equal(JSON.parse(events.at(-1)).kind, "result");
});

test("a context frame expires even without another application event", (t) => {
  t.mock.timers.enable({ apis: ["setTimeout"] });
  const { host, send, events } = hostFixture();
  send({ kind: "state", enabled: true, analysis: true, shared: true });
  send({
    kind: "context",
    id: 1,
    goal: "Slides",
    look: "Native",
    points: 3,
    formal: false,
  });
  t.mock.timers.tick(45001);
  host.answer(material, "Kürzer");
  assert.equal(JSON.parse(events.at(-1)).carry, undefined);
});

test("a style is independent of working memory and requires consent", async () => {
  let actual;
  const { events, send } = hostFixture(async (_, payload) => {
    actual = payload;
    return { text: material, model: "fixture" };
  });
  const style = { look: "Studio", points: 4, formal: true };
  const draft = { kind: "draft", task: "Reply", id: 2, text: material, style };
  send({ kind: "state", enabled: true });
  send(draft);
  assert.equal(JSON.parse(events.at(-1)).kind, "failed");
  send({ kind: "state", enabled: true, useStyle: true });
  send({ ...draft, style: { ...style, look: "untrusted" } });
  assert.equal(actual, undefined);
  send(draft);
  await next();
  assert.deepEqual(actual, { text: material, task: "Reply", style });
});

test("a missing profile cannot use a later login without reactivation", async () => {
  let key = null,
    calls = 0;
  const { send, events } = hostFixture(() => calls++, {
    profile: async () => key && { key },
    accountKey: () => key,
  });
  await next();
  key = "a".repeat(64);
  send({ kind: "state", enabled: true });
  send({ kind: "draft", id: 1, ...input });
  await next();
  assert.equal(calls, 0);
  assert.equal(JSON.parse(events.at(-1)).version, 2);
  send({ kind: "draft", id: 2, ...input, version: 2 });
  assert.equal(calls, 0);
});

test("no answers after a change of identity or pause during profile lookup", async () => {
  let key = "a".repeat(64);
  const { host, send, events } = hostFixture(undefined, {
    profile: async () => ({ key }),
  });
  await next();
  send({ kind: "state", enabled: true, analysis: true });
  const stopped = host.answer(material);
  host.pause();
  await stopped;
  send({ kind: "state", enabled: true, analysis: true });
  key = "b".repeat(64);
  await host.answer(material);
  await next();
  assert(!events.join("").includes(material));
  assert.equal(JSON.parse(events.at(-1)).version, 2);
  send({ kind: "state", version: 2, enabled: true, analysis: true });
  await host.answer(material);
  assert.equal(JSON.parse(events.at(-1)).text, material);
});

test("parallel work survives a foreground switch, rejects duplicate jobs and returns only to the pinned lane", async () => {
  const jobs = [];
  const { events, send } = hostFixture(
    (_, q, signal) =>
      new Promise((resolve) => jobs.push({ q, signal, resolve })),
  );
  send({ kind: "state", enabled: true });
  send({ kind: "draft", id: 2, ...input, parallel: true });
  send({ kind: "draft", id: 3, ...input });
  send({ kind: "draft", id: 4, ...input, parallel: true });
  await next();
  assert.equal(jobs.length, 2);
  assert.deepEqual(jobs[0].q, input);
  assert.equal(JSON.parse(events.at(-1)).kind, "failed");
  send({ kind: "cancel" });
  assert.equal(jobs[0].signal.aborted, false);
  assert.equal(jobs[1].signal.aborted, true);
  jobs[1].resolve({ text: "Falscher Auftrag" });
  jobs[0].resolve({ text: "Der eigene Entwurf bleibt bestehen." });
  await next();
  const replies = events
    .map((x) => JSON.parse(x))
    .filter((x) => x.kind === "result");
  assert.deepEqual(
    replies.map((r) => [r.id, r.parallel]),
    [[2, true]],
  );
});
test("parallel drafts cannot cross a pause, cancellation, account boundary or close", async () => {
  for (const stop of ["pause", "cancel", "settings", "close", "state"]) {
    let finish, signal;
    const { events, send, host } = hostFixture(
      (_, q, s) =>
        new Promise((resolve) => {
          finish = resolve;
          signal = s;
        }),
    );
    send({ kind: "state", enabled: true });
    send({ kind: "draft", id: 2, parallel: true, ...input });
    await next();
    if (stop === "cancel" || stop === "state")
      send({ kind: stop, enabled: false, parallel: true });
    else host[stop]();
    assert(signal.aborted, stop);
    finish({ text: "Verspätete Antwort" });
    await next();
    assert(!events.join("").includes("Verspätete Antwort"));
  }
});
test("a parallel request cannot borrow a live context, switch to a desktop tool or bypass opt-in style", async () => {
  let calls = 0;
  const { send, events } = hostFixture(() => {
    calls++;
  });
  send({ kind: "state", enabled: true, shared: true, analysis: true });
  send({ kind: "context", id: 1, goal: "Slides" });
  for (const data of [
    { frame: 1 },
    { task: "Desktop" },
    { style: { look: "Studio", points: 3, formal: true } },
    { text: "API key: not-a-credential" },
  ])
    send({ kind: "draft", id: 2, ...input, parallel: true, ...data });
  await next();
  assert.equal(calls, 0);
  assert.equal(events.filter((x) => x.includes('"failed"')).length, 4);
});
