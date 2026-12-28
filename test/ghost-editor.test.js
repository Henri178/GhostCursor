const test = require("node:test");
const assert = require("node:assert/strict");
const vm = require("node:vm");
const fs = require("node:fs");
const path = require("node:path");

const src = fs.readFileSync(
  path.resolve(__dirname, "../ghost/vscode/extension.js"),
  "utf8",
);

// The real extension owns the job map and dialog sequencing. A stand-in
// transfer records which document is affected without touching a real editor.
function editorFixture() {
  const commands = new Map(),
    transfers = [],
    notices = [],
    prompts = [];
  const views = Array.from({ length: 5 }, (_, i) => ({
    document: { fileName: "Test " + (i + 1) + ".txt" },
  }));
  const status = {
    show() {
      this.visible = true;
    },
    hide() {
      this.visible = false;
    },
  };
  const picks = [],
    files = [];
  const ui = {
    activeTextEditor: views[0],
    createStatusBarItem: () => status,
    onDidChangeActiveTextEditor: () => {},
    onDidChangeVisibleTextEditors: () => {},
    showQuickPick: async (items, options) => {
      prompts.push(options.title);
      return picks.shift()?.(items);
    },
    showOpenDialog: async () => files.shift(),
    setStatusBarMessage: (message) => notices.push(message),
    showWarningMessage: (message) => notices.push(message),
    showInformationMessage: async (...args) => {
      prompts.push(args);
      return undefined;
    },
  };
  class Transfer {
    constructor(editor, changed, acrossTabs) {
      this.document = editor.document;
      this.changed = changed;
      this.line = 2;
      this.until = Date.now() + 120000;
      this.acrossTabs = acrossTabs;
      this.closed = false;
      transfers.push(this);
    }
    stop(reason) {
      if (this.closed) return;
      this.closed = true;
      this.changed(this, reason);
    }
    waitForExport(uri) {
      this.folder = uri.fsPath.toLowerCase();
      this.changed(this);
    }
    setFile(uri) {
      this.file = uri.fsPath;
      this.changed(this);
    }
    canReviewBeside(active) {
      return (
        !!this.file &&
        this.acrossTabs &&
        active.document !== this.document &&
        !this.closed
      );
    }
    previewBeside(active) {
      assert.equal(active, ui.activeTextEditor);
      this.reviewing = true;
      return "Bericht";
    }
    insert() {
      assert.fail("no insertion without explicit confirmation");
    }
  }
  const vscode = {
    window: ui,
    StatusBarAlignment: { Left: 1 },
    commands: { registerCommand: (name, fn) => commands.set(name, fn) },
  };
  const context = {
    module: {},
    require(name) {
      if (name === "vscode") return vscode;
      if (name === "./transfer") return { Transfer };
      throw Error(name);
    },
  };
  vm.runInNewContext(src, context);
  context.module.exports.activate({ subscriptions: [] });
  const run = (name) => commands.get("ghostcursor." + name)();
  const activate = (i) => {
    ui.activeTextEditor = views[i];
  };
  async function reserve(i, source = "Bericht.txt", wait = false) {
    activate(i);
    picks.push((items) => items[wait ? 0 : 1]);
    files.push([{ fsPath: source }]);
    await run("reserveAcross");
    return transfers.at(-1);
  }
  return {
    run,
    reserve,
    activate,
    transfers,
    notices,
    picks,
    files,
    ui,
    status,
    prompts,
  };
}

test("abandoning a replacement never discards the original editor reservation", async () => {
  const f = editorFixture();
  const original = await f.reserve(0);
  await f.run("reserveAcross");
  assert(!original.closed);
  f.picks.push((items) => items[1]);
  await f.run("reserveAcross");
  assert(!original.closed);
  const updated = await f.reserve(0, "Nachtrag.txt");
  assert(original.closed && !updated.closed);
  await f.run("cancel");
  assert(updated.closed);
});

test("cancel while choosing a replacement prevents a late file dialog resurrecting it", async () => {
  const f = editorFixture();
  const original = await f.reserve(0);
  let deliver;
  f.picks.push((items) => items[1]);
  f.files.push(
    new Promise((resolve) => {
      deliver = resolve;
    }),
  );
  const replacing = f.run("reserveAcross");
  await new Promise((resolve) => setImmediate(resolve));
  await f.run("cancel");
  deliver([{ fsPath: "Neu.txt" }]);
  await replacing;
  assert(original.closed && f.transfers.at(-1).closed);
  assert(!f.status.visible);
});

test("select a hidden reservation to cancel without changing the active editor", async () => {
  const f = editorFixture();
  const first = await f.reserve(0);
  const second = await f.reserve(1, "Ausgabe", true);
  f.activate(2);
  const before = f.ui.activeTextEditor;
  f.picks.push(
    (items) => {
      assert.equal(items.length, 2);
      assert(items[1].description.includes("3"));
      return items[1];
    },
    (items) => items.find((x) => x.action === "cancel"),
  );
  await f.run("manage");
  assert(second.closed && !first.closed);
  assert.equal(f.ui.activeTextEditor, before);
});

test("a stale picker cannot redirect an earlier decision to a replacement on the same document", async () => {
  const f = editorFixture();
  const original = await f.reserve(0);
  let finish;
  f.picks.push(
    (items) => items[0],
    (items) =>
      new Promise((resolve) => {
        finish = () => resolve(items.find((x) => x.action === "cancel"));
      }),
  );
  const pending = f.run("manage");
  await new Promise((resolve) => setImmediate(resolve));
  const replacement = await f.reserve(0, "Andere.txt");
  finish();
  await pending;
  assert(original.closed && !replacement.closed);
});

test("a manager row never approves a write or selects a second file by itself", async () => {
  const f = editorFixture();
  const first = await f.reserve(0);
  const second = await f.reserve(1, "Abgabe.txt");
  f.activate(2);
  f.picks.push(
    (items) => items[1],
    (items) => items.find((x) => x.action === "review"),
  );
  await f.run("manage");
  const modal = f.prompts.at(-1);
  assert.equal(modal[1].modal, true);
  assert.match(modal[1].detail, /Test 2\.txt[\s\S]*Abgabe\.txt[\s\S]*Bericht/);
  assert(!first.closed && second.closed);
});

test("a fifth document and reusing a watched folder preserve existing jobs", async () => {
  const f = editorFixture();
  const first = await f.reserve(0, "Ausgaben", true);
  const second = await f.reserve(1);
  const collision = await f.reserve(1, "AUSGABEN", true);
  assert(collision.closed && !first.closed && !second.closed);
  const third = await f.reserve(2);
  const fourth = await f.reserve(3);
  f.activate(4);
  const count = f.transfers.length;
  await f.run("reserveAcross");
  assert.equal(f.transfers.length, count);
  assert.equal(f.status.command, "ghostcursor.manage");
  assert.equal(f.status.text, "GhostCursor · 4 Vormerkungen");
  assert([first, second, third, fourth].every((job) => !job.closed));
});

test("a pending choice expires on export arrival, timeout or review in another dialog", async () => {
  for (const [wait, change] of [
    [true, (job) => (job.file = "Neu.txt")],
    [true, (job) => (job.until = Date.now() - 1)],
    [false, (job) => (job.reviewing = true)],
  ]) {
    const f = editorFixture();
    const original = await f.reserve(
      0,
      wait ? "Ausgaben" : "Bericht.txt",
      wait,
    );
    f.picks.push(
      (items) => items[0],
      (items) => {
        change(original);
        return items.find((x) => x.action === "cancel");
      },
    );
    await f.run("manage");
    assert(!original.closed);
    assert.match(f.notices.at(-1), /neu auswählen/);
  }
});
