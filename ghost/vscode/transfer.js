const fs = require("node:fs");
const path = require("node:path");
const vscode = require("vscode");

function local(uri) {
  return (
    uri.scheme === "file" && !uri.authority && !uri.fsPath.startsWith("\\\\")
  );
}

function requireReady(
  condition,
  text = "Ziel geändert. Bitte erneut vormerken.",
) {
  if (!condition) throw new Error(text);
}

function stamp(file) {
  const stat = fs.lstatSync(file, { bigint: true });
  requireReady(
    stat.isFile() && stat.nlink === 1n && stat.size > 0n && stat.size <= 16000n,
    "Bitte eine kurze, lokale Textdatei wählen.",
  );
  return [stat.dev, stat.ino, stat.size, stat.mtimeNs, stat.ctimeNs].join("/");
}

function read(file, expected) {
  requireReady(stamp(file) === expected);
  const fd = fs.openSync(file, "r");
  try {
    const data = Buffer.alloc(16001);
    const length = fs.readSync(fd, data, 0, data.length, 0);
    requireReady(
      length <= 16000 &&
        fs.fstatSync(fd).size === length &&
        stamp(file) === expected,
    );
    const text = new TextDecoder("utf-8", { fatal: true }).decode(
      data.subarray(0, length),
    );
    requireReady(
      text.trim() &&
        text.length <= 4000 &&
        !/[\u0000-\u0008\u000b\u000c\u000e-\u001f\u007f\u202a-\u202e\u2066-\u2069]/u.test(
          text,
        ),
      "Bitte lesbaren UTF-8-Text mit höchstens 4.000 Zeichen wählen.",
    );
    return text;
  } finally {
    fs.closeSync(fd);
  }
}

// All positions in a content-change event refer to the document before
// that event. A reserved line never absorbs text added at its own offset.
class Transfer {
  constructor(editor, changed, acrossTabs = false) {
    requireReady(
      editor && editor.selections.length === 1 && editor.selection.isEmpty,
      "Bitte den Cursor in eine leere Zeile setzen.",
    );
    this.editor = editor;
    this.acrossTabs = acrossTabs;
    this.document = editor.document;
    const doc = this.document;
    requireReady(
      !vscode.env.remoteName &&
        vscode.workspace.isTrusted &&
        (local(doc.uri) || doc.uri.scheme === "untitled"),
      "Bitte einen lokalen Editor verwenden.",
    );
    const line = doc.lineAt(editor.selection.active.line);
    requireReady(
      !line.text.length,
      "Bitte eine vollständig leere Zeile wählen.",
    );
    this.offset = doc.offsetAt(line.range.start);
    this.version = doc.version;
    this.changed = changed;
    this.until = Date.now() + 120000;
    this.subscriptions = [
      vscode.workspace.onDidChangeTextDocument((event) => this.track(event)),
      vscode.workspace.onDidCloseTextDocument((closed) => {
        if (closed === doc) this.stop("Dokument geschlossen");
      }),
      vscode.window.onDidChangeActiveTextEditor((active) => {
        if (this.reviewing) {
          if (active !== this.reviewEditor) this.stop("Editor gewechselt");
          return;
        }
        if (active === this.editor) return;
        if (!acrossTabs) return this.stop("Editor gewechselt");
        // A tab may reopen the same in-memory buffer with a fresh view.
        // Never follow a path to a different or reloaded TextDocument.
        if (active?.document === doc && this.vacant()) this.editor = active;
        this.changed(this);
      }),
      vscode.window.onDidChangeVisibleTextEditors(() => {
        if (this.reviewing && !this.visibleOnce())
          this.stop("Zielansicht geändert");
      }),
      vscode.window.onDidChangeTextEditorSelection(
        ({ textEditor, selections }) => {
          if (
            this.reviewing &&
            textEditor === this.editor &&
            this.intersects(selections)
          )
            this.stop("Zielzeile ausgewählt");
        },
      ),
    ];
    this.timer = setTimeout(() => this.stop("Vormerkung abgelaufen"), 120000);
  }

  track(event) {
    if (
      this.closed ||
      event.document !== this.document ||
      !event.contentChanges.length
    )
      return;
    if (this.reviewing || this.document.version !== this.version + 1)
      return this.stop("Text während der Prüfung geändert");
    let delta = 0;
    for (const change of event.contentChanges) {
      if (change.rangeOffset > this.offset) continue;
      if (change.rangeOffset + change.rangeLength >= this.offset)
        return this.stop("Vorgemerkte Zeile bearbeitet");
      delta += change.text.length - change.rangeLength;
    }
    this.offset += delta;
    this.version = this.document.version;
    if (!this.vacant()) this.stop("Vorgemerkte Zeile belegt");
    else this.changed(this);
  }

  get line() {
    return this.document.positionAt(this.offset).line;
  }

  vacant() {
    const doc = this.document;
    if (doc.isClosed || doc.version !== this.version) return false;
    const line = doc.lineAt(this.line);
    return doc.offsetAt(line.range.start) === this.offset && line.text === "";
  }

  setFile(uri) {
    requireReady(
      !this.closed &&
        !this.file &&
        local(uri) &&
        path.extname(uri.fsPath).toLowerCase() === ".txt",
    );
    this.signature = stamp(uri.fsPath);
    this.file = uri.fsPath;
    this.watcher?.close();
    this.changed(this);
  }

  waitForExport(uri) {
    requireReady(
      !this.closed && local(uri) && fs.lstatSync(uri.fsPath).isDirectory(),
    );
    const eligible = (name) =>
      /^GhostCursor - [^\\/:*?"<>|\r\n]{1,90}\.txt$/iu.test(name);
    const names = () => fs.readdirSync(uri.fsPath).filter(eligible);
    const known = new Set(names().map((name) => name.toLowerCase()));
    const inspect = () => {
      if (this.closed || this.file) return;
      try {
        const added = names().filter((name) => !known.has(name.toLowerCase()));
        if (added.length > 1) return this.stop("Mehrere Exporte gefunden");
        if (added.length === 1)
          this.setFile(vscode.Uri.file(path.join(uri.fsPath, added[0])));
      } catch {
        this.stop("Export nicht verfügbar");
      }
    };
    this.watcher = fs.watch(uri.fsPath, { recursive: false }, (_, name) => {
      if (!name || eligible(name)) inspect();
    });
    this.watcher.on("error", () => this.stop("Ordner nicht verfügbar"));
    inspect();
    if (!this.closed) this.changed(this);
  }

  visibleOnce() {
    const views = vscode.window.visibleTextEditors.filter(
      (view) => view.document === this.document,
    );
    return views.length === 1 && views[0] === this.editor;
  }

  intersects(selections) {
    return selections.some(
      (s) => s.start.line <= this.line && s.end.line >= this.line,
    );
  }

  canReviewBeside(active) {
    return Boolean(
      active &&
      active === vscode.window.activeTextEditor &&
      this.acrossTabs &&
      !this.closed &&
      this.file &&
      active.document !== this.document &&
      !active.document.isClosed &&
      (local(active.document.uri) ||
        active.document.uri.scheme === "untitled") &&
      this.visibleOnce() &&
      this.editor.viewColumn !== undefined &&
      active.viewColumn !== undefined &&
      active.viewColumn !== this.editor.viewColumn &&
      vscode.window.visibleTextEditors.includes(active),
    );
  }

  check(active) {
    requireReady(
      !this.closed &&
        this.file &&
        Date.now() < this.until &&
        this.vacant() &&
        active === vscode.window.activeTextEditor &&
        (active === this.editor
          ? this.visibleOnce()
          : this.canReviewBeside(active)) &&
        !vscode.env.remoteName &&
        vscode.workspace.isTrusted,
    );
    requireReady(
      !this.intersects(this.editor.selections),
      "Bitte zuerst in einer anderen Zeile weiterarbeiten.",
    );
  }

  preview() {
    return this.beginReview(this.editor);
  }

  previewBeside(active) {
    requireReady(this.canReviewBeside(active));
    return this.beginReview(active);
  }

  beginReview(active) {
    this.check(active);
    requireReady(!this.reviewing);
    this.reviewEditor = active;
    this.reviewing = true;
    this.body = read(this.file, this.signature);
    return this.body;
  }

  async insert() {
    this.check(this.reviewEditor);
    requireReady(
      this.reviewing &&
        this.body &&
        read(this.file, this.signature) === this.body,
    );
    const position = this.document.positionAt(this.offset);
    const body = this.body;
    this.stop();
    // TextEditor.edit sends a versioned edit and preserves the user's selection.
    return this.editor.edit((edit) => edit.insert(position, body));
  }

  stop(reason) {
    if (this.closed) return;
    this.closed = true;
    clearTimeout(this.timer);
    this.watcher?.close();
    for (const item of this.subscriptions) item.dispose();
    this.body = undefined;
    this.changed(this, reason);
  }
}

module.exports = { Transfer };
