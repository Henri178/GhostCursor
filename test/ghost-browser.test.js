const test = require("node:test");
const assert = require("node:assert/strict");
const { readFileSync } = require("node:fs");
const path = require("node:path");
const vm = require("node:vm");
const { checkBytes } = require("../scripts/ghost-privacy");
const { example } = require("../ghost/Tests/browser-demo.cjs");

const source = (name) =>
  readFileSync(path.join(__dirname, "../ghost/browser", name), "utf8");

test("browser handoff has no persistent hosts, external messages or network API", () => {
  const manifest = JSON.parse(source("manifest.json"));
  assert.deepEqual(Object.keys(manifest).sort(), [
    "action",
    "background",
    "content_security_policy",
    "description",
    "incognito",
    "manifest_version",
    "minimum_chrome_version",
    "name",
    "permissions",
    "version",
  ]);
  assert.equal(manifest.manifest_version, 3);
  assert.deepEqual(manifest.permissions, ["activeTab", "scripting"]);
  assert.deepEqual(manifest.background, { service_worker: "worker.js" });
  assert.equal(manifest.incognito, "not_allowed");
  assert.equal(
    manifest.content_security_policy.extension_pages,
    "default-src 'self'; connect-src 'none'; object-src 'none'; base-uri 'none'; form-action 'none'",
  );
  for (const name of [
    "worker.js",
    "field.js",
    "review.js",
    "manifest.json",
    "review.css",
    "review.html",
    "README.md",
  ]) {
    const text = source(name);
    checkBytes(Buffer.from(text));
    if (name.endsWith(".js")) {
      assert.doesNotThrow(() => new vm.Script(text));
      assert.doesNotMatch(
        text,
        /\b(fetch|XMLHttpRequest|sendBeacon|WebSocket|localStorage|sessionStorage|indexedDB|clipboard|eval|innerHTML|postMessage|requestSubmit|execCommand)\b|\.submit\(|\.focus\(|\.click\(|chrome\.(storage|debugger|downloads)\b/,
      );
    }
  }
});

function browser({
  live = {},
  injection = {},
  focused = true,
  failOpen = false,
} = {}) {
  const origin = "https://test.invalid";
  const tab = {
    id: 8,
    windowId: 3,
    active: true,
    status: "complete",
    url: origin + "/form",
  };
  const binding = {
    key: "field-key",
    origin,
    expires: 40000,
    label: "Bericht",
  };
  let click,
    receive,
    sequence = 0;
  const opened = [],
    calls = [],
    timers = [];
  const chrome = {
    action: { onClicked: { addListener: (fn) => (click = fn) } },
    runtime: {
      id: "addon",
      getURL: (file) => "chrome-extension://addon/" + file,
      onMessage: { addListener: (fn) => (receive = fn) },
    },
    windows: { get: async () => ({ focused }) },
    tabs: {
      get: async () => ({ ...tab, ...live }),
      create: async ({ windowId, url }) => {
        if (failOpen) throw new Error("no window");
        const created = { id: 20 + opened.length, active: true, windowId, url };
        opened.push(created);
        return created;
      },
    },
    scripting: {
      executeScript: async (action) => {
        calls.push(structuredClone(action));
        return [
          { frameId: 0, documentId: "doc", result: binding, ...injection },
        ];
      },
    },
  };
  vm.runInNewContext(source("worker.js"), {
    chrome,
    URL,
    crypto: { randomUUID: () => "request-" + ++sequence },
    setTimeout: (fn) => timers.push(fn),
  });
  async function take(override = {}, msg = "take") {
    const review = opened.at(-1);
    let response;
    receive(
      msg,
      { id: "addon", url: review?.url, frameId: 0, tab: review, ...override },
      (value) => (response = structuredClone(value)),
    );
    await new Promise((resolve) => setImmediate(resolve));
    return response;
  }
  return {
    click: (params) => click({ ...tab, ...params }),
    take,
    opened,
    calls,
    timers,
    binding,
  };
}

test("only the original active review tab can redeem the ticket, once", async () => {
  const b = browser();
  await b.click();
  assert.deepEqual(b.calls, [{ target: { tabId: 8 }, files: ["field.js"] }]);
  assert.equal(
    b.opened[0].url,
    "chrome-extension://addon/review.html#request-1",
  );
  for (const patch of [
    { id: "other" },
    { frameId: 3 },
    { url: "chrome-extension://addon/review.html" },
    { tab: null },
    { tab: { ...b.opened[0], id: 99 } },
    { tab: { ...b.opened[0], windowId: 55 } },
    { tab: { ...b.opened[0], active: false } },
  ]) {
    assert.ok(!(await b.take(patch)));
  }
  assert.equal(await b.take({}, "send"), undefined);
  assert.deepEqual(await b.take(), {
    ...b.binding,
    documentId: "doc",
    tabId: 8,
    windowId: 3,
  });
  assert.ok(!(await b.take()));
});

test("no page access for untrusted schemes, incognito or inactive tabs", async () => {
  const b = browser();
  for (const params of [{ incognito: true }, { active: false }, { id: null }])
    await b.click(params);
  assert.equal(b.opened.length, 0);
  for (const url of [
    "http://localhost.example.net/",
    "http://test.invalid/",
    "file:///draft.txt",
    "data:,hello",
    "chrome://extensions/",
  ]) {
    await b.click({ url });
    assert.ok(!(await b.take()));
  }
  assert.deepEqual(b.calls, []);
});

test("navigation, a lost window or a pending navigation cannot open a stale review", async () => {
  for (const options of [
    { live: { active: false } },
    { live: { windowId: 4 } },
    { focused: false },
    { live: { url: "https://test.invalid/changed" } },
    { live: { pendingUrl: "https://test.invalid/changed" } },
    { live: { status: "loading" } },
    { failOpen: true },
  ]) {
    const b = browser(options);
    await b.click();
    assert.equal(b.opened.length, 0);
  }
});

test("wrong document, child frame, different origin and expired tickets fail closed", async () => {
  for (const injection of [
    { frameId: 3 },
    { documentId: "" },
    { result: { origin: "https://another.invalid" } },
  ]) {
    const b = browser({ injection });
    await b.click();
    assert.ok(!(await b.take()));
  }
  const b = browser();
  await b.click();
  for (const stop of b.timers) stop();
  assert.ok(!(await b.take()));
});

test("local example accepts only its own form and never receives a submitted draft", async (t) => {
  const { server, url, submissions } = await example();
  t.after(() => server.close());
  assert.equal(server.address().address, "127.0.0.1");
  const response = await fetch(url);
  assert.equal(response.status, 200);
  assert.match(
    response.headers.get("content-security-policy"),
    /form-action 'none'/,
  );
  assert.doesNotMatch(await response.text(), /<script/i);
  assert.equal(submissions(), 0);
  assert.equal((await fetch(url + "private")).status, 404);
  assert.equal((await fetch(url + "submit", { method: "POST" })).status, 404);
  assert.equal(submissions(), 1);
});
