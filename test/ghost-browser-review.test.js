// Deterministic races between the user's approval, the second read and
// delivery. Real tab visibility and trusted gestures run in browser.cjs.
const test = require("node:test");
const assert = require("node:assert/strict");
const vm = require("node:vm");
const fs = require("node:fs");
const path = require("node:path");
const source = fs.readFileSync(
  path.resolve(__dirname, "../ghost/browser/review.js"),
  "utf8",
);
const flush = () => new Promise((resolve) => setImmediate(resolve));

function event() {
  const handlers = new Set();
  return {
    addListener: (handler) => handlers.add(handler),
    removeListener: (handler) => handlers.delete(handler),
    fire: (...args) => {
      for (const handler of handlers) handler(...args);
    },
    size: () => handlers.size,
  };
}

async function fixture({ ack = "inserted", line, paragraph } = {}) {
  const events = {};
  const elements = new Map();
  function element(id) {
    if (!elements.has(id))
      elements.set(id, {
        addEventListener: (name, fn) => {
          events[id + "." + name] = fn;
        },
        removeEventListener: (name) => {
          delete events[id + "." + name];
        },
      });
    return elements.get(id);
  }
  const doc = {
    hidden: false,
    hasFocus: () => !doc.hidden,
    getElementById: element,
    body: { dataset: {} },
  };
  const timer = new Map();
  const controller = { id: 11, active: true, windowId: 3 };
  const target = { id: 12, active: false, windowId: 3, status: "complete" };
  const working = { id: 13, active: false, windowId: 3, status: "complete" };
  const win = { focused: true, state: "normal" };
  const writes = [],
    releases = [];
  const tabs = {
    onActivated: event(),
    onDetached: event(),
    onUpdated: event(),
    onRemoved: event(),
    onReplaced: event(),
    get: async (id) => [target, working].find((tab) => tab.id === id),
    getCurrent: async () => controller,
  };
  const windows = { onFocusChanged: event(), get: async () => win };
  let now = 1000;
  const chrome = {
    tabs,
    windows,
    runtime: {
      sendMessage: async () => ({
        windowId: 3,
        tabId: 12,
        documentId: "doc",
        key: "one",
        kind: "Mehrzeiliges Textfeld",
        origin: "https://example.invalid",
        label: "Bericht",
        line,
        paragraph,
        expires: 121000,
      }),
    },
    scripting: {
      executeScript: async (operation) => {
        if (operation.args.length === 1) {
          releases.push(operation.target.tabId);
          return [];
        }
        writes.push(
          structuredClone({ target: operation.target, args: operation.args }),
        );
        if (ack === "lost") return new Promise(() => {});
        return [{ documentId: "doc", result: ack }];
      },
    },
  };
  const context = {
    ResizeObserver: class {
      observe() {}
      disconnect() {}
    },
    window: element("window"),
    document: doc,
    chrome,
    history: { replaceState() {} },
    location: { pathname: "/review.html" },
    TextDecoder,
    navigator: { userActivation: { isActive: true } },
    Date: { now: () => now },
    performance: { now: () => now },
    setInterval: () => -1,
    clearInterval() {},
    setTimeout: (fn, delay) => {
      timer.set(delay, fn);
      return delay;
    },
    clearTimeout: (id) => timer.delete(id),
  };
  await vm.runInNewContext(source, context);
  const bytes = new TextEncoder().encode("Jahresvergleich");
  const file = {
    name: "Test.txt",
    size: bytes.length,
    arrayBuffer: async () => bytes.buffer,
  };
  element("source").files = [file];
  await events["source.change"]();
  assert.equal(element("insert").disabled, line != null || paragraph != null);
  function approve(mode = "now", trusted = true) {
    element(mode).checked = true;
    events["insert.click"]({ isTrusted: trusted });
  }
  function changeTab(id = working.id) {
    doc.hidden = true;
    controller.active = false;
    working.active = true;
    tabs.onActivated.fire({ windowId: 3, tabId: id });
  }
  return {
    element,
    file,
    approve,
    changeTab,
    writes,
    releases,
    controller,
    working,
    target,
    tabs,
    win,
    windows,
    events,
    state: () => doc.body.dataset.state,
    tick: (delay) => {
      now += delay;
      timer.get(delay)?.();
      timer.delete(delay);
    },
    advance: (ms) => {
      now += ms;
    },
    value: (id) => element(id).textContent,
  };
}

test("a rich paragraph needs separate consent, bound to its position and final text", async () => {
  const f = await fixture({ paragraph: 2 });
  assert.match(f.value("position"), /Absatz 2/);
  const keep = f.element("keep");
  keep.checked = true;
  f.events["keep.change"]({ isTrusted: false });
  f.approve();
  assert.equal(f.writes.length, 0);
  const trusted = { isTrusted: true };
  keep.checked = true;
  f.events["keep.change"](trusted);
  f.events["edit.click"](trusted);
  f.element("revision").value = "Korrigierter Entwurf";
  f.events["revision.input"]();
  f.events["apply.click"](trusted);
  f.approve();
  assert.equal(f.writes.length, 0);
  keep.checked = true;
  f.events["keep.change"](trusted);
  f.approve();
  await flush();
  assert.deepEqual(f.writes[0].args, [
    "one",
    "Korrigierter Entwurf",
    3000,
    null,
    2,
  ]);
  assert.equal(f.value("position"), "");
});

test("inserting into an existing draft requires a separate trusted line confirmation", async () => {
  const f = await fixture({ line: 3 });
  const keep = f.element("keep");
  assert.equal(f.element("insert").disabled, true);
  keep.checked = true;
  f.events["keep.change"]({ isTrusted: false });
  f.approve();
  assert.equal(f.writes.length, 0);
  keep.checked = true;
  f.events["keep.change"]({ isTrusted: true });
  f.approve();
  await flush();
  assert.deepEqual(f.writes[0].args, ["one", "Jahresvergleich", 3000, 3]);
  assert.equal(f.value("position"), "");
});

test("reviewed edits stay separate from the original and need a new line confirmation", async () => {
  const f = await fixture({ line: 2 });
  const trusted = { isTrusted: true };
  function confirm() {
    f.element("keep").checked = true;
    f.events["keep.change"](trusted);
  }
  confirm();
  f.events["edit.click"](trusted);
  f.approve();
  assert.equal(f.writes.length, 0);
  f.element("revision").value = "Eigene Änderung\nNeu";
  f.events["revision.input"]();
  f.events["apply.click"](trusted);
  assert.equal(f.value("preview"), "Eigene Änderung\nNeu");
  f.approve();
  assert.equal(f.writes.length, 0);
  confirm();
  f.approve();
  await flush();
  assert.deepEqual(f.writes[0].args, ["one", "Eigene Änderung\nNeu", 3000, 2]);
  assert.equal(f.element("revision").value, "");
});

test("unsafe edits, loss of the original and cancellation never deliver a correction", async () => {
  const trusted = { isTrusted: true };
  for (const body of ["  ", "a".repeat(4001), "Nord\u202eSüd", "a\u0000b"]) {
    const f = await fixture();
    f.events["edit.click"](trusted);
    f.element("revision").value = body;
    f.events["revision.input"]();
    f.events["apply.click"](trusted);
    f.approve();
    await flush();
    assert.equal(f.writes.length, 0);
    f.events["cancel.click"]();
    assert.equal(f.element("revision").value, "");
  }
  const f = await fixture();
  f.events["edit.click"](trusted);
  f.element("revision").value = "Zusatz";
  f.events["revision.input"]();
  f.events["apply.click"](trusted);
  f.file.arrayBuffer = async () =>
    new TextEncoder().encode("Neue Fassung").buffer;
  f.approve();
  await flush();
  assert.equal(f.state(), "blocked");
  assert.equal(f.writes.length, 0);
});

test("a brief foreground change during a direct recheck revokes approval", async () => {
  for (const lose of [
    (f) => f.windows.onFocusChanged.fire(4),
    (f) => f.events["window.blur"](),
  ]) {
    const f = await fixture();
    f.approve();
    lose(f);
    await flush();
    assert.equal(f.writes.length, 0);
    assert.equal(f.state(), "blocked");
    assert.deepEqual(f.releases, [12]);
  }
});

test("only explicit tab approval and a stable third tab permit delivery", async () => {
  const f = await fixture();
  f.approve("tab", false);
  assert.equal(f.writes.length, 0);
  f.approve("tab");
  assert.equal(f.writes.length, 0);
  f.changeTab();
  assert.equal(f.writes.length, 0);
  f.tick(1000);
  await flush();
  assert.equal(f.state(), "done");
  assert.deepEqual(f.writes, [
    {
      target: { tabId: 12, documentIds: ["doc"] },
      args: ["one", "Jahresvergleich", 4000],
    },
  ]);
  for (const name of ["field", "kind", "site", "preview", "filename"])
    assert.equal(f.value(name), "");
  assert.equal(
    f.tabs.onActivated.size() +
      f.tabs.onRemoved.size() +
      f.tabs.onUpdated.size() +
      f.windows.onFocusChanged.size(),
    0,
  );
});

test("cancellation, return, navigation, timeout and foreground loss stop a pending tab write", async () => {
  for (const stop of [
    (f) => f.events["cancel.click"](),
    (f) => f.tabs.onActivated.fire({ windowId: 3, tabId: 11 }),
    (f) => f.tabs.onActivated.fire({ windowId: 3, tabId: 15 }),
    (f) => f.tabs.onUpdated.fire(13, { status: "loading" }),
    (f) => f.tabs.onDetached.fire(12),
    (f) => f.tabs.onRemoved.fire(13),
    (f) => f.tabs.onReplaced.fire(20, 12),
    (f) => f.windows.onFocusChanged.fire(-1),
    (f) => {
      f.win.focused = false;
    },
    (f) => {
      f.target.pendingUrl = "https://example.invalid/";
    },
    (f) => {
      f.target.active = true;
    },
    (f) => {
      f.controller.windowId = 6;
    },
    (f) => {
      f.working.frozen = true;
    },
    (f) => {
      f.working.active = false;
    },
    (f) => f.advance(12500),
  ]) {
    const f = await fixture();
    f.approve("tab");
    f.changeTab();
    stop(f);
    f.tick(1000);
    await flush();
    assert.equal(f.writes.length, 0, String(stop));
    assert.deepEqual(f.releases, [12]);
  }
});

test("a second switch during asynchronous checks cannot revive the old ticket", async () => {
  const f = await fixture();
  f.approve("tab");
  f.changeTab();
  f.tick(1000);
  f.tabs.onActivated.fire({ windowId: 3, tabId: 14 });
  await flush();
  assert.equal(f.state(), "blocked");
  assert.equal(f.writes.length, 0);
});

test("a site veto clears the approved draft and never invites an automatic retry", async () => {
  const f = await fixture({ ack: "veto" });
  f.approve("tab");
  f.changeTab();
  f.tick(1000);
  await flush();
  assert.equal(f.state(), "blocked");
  assert.match(f.value("title"), /abgelehnt/);
  assert.match(f.value("status"), /bereits zur Prüfung erhalten/);
  assert.equal(f.value("preview"), "");
  f.tick(5000);
  f.approve();
  await flush();
  assert.equal(f.writes.length, 1);
});

test("a lost acknowledgement or site rewrite never repeats the insertion", async () => {
  for (const ack of ["lost", "inspect"]) {
    const f = await fixture({ ack });
    f.approve();
    await flush();
    f.tick(5000);
    await flush();
    f.approve();
    assert.equal(f.state(), "inspect");
    assert.equal(f.writes.length, 1);
    assert.equal(f.value("preview"), "");
  }
});
