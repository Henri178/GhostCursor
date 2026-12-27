const assert = require("node:assert/strict");
const fs = require("node:fs");
const path = require("node:path");
const os = require("node:os");
const vscode = require("vscode");
const { execFile } = require("node:child_process");
const { promisify } = require("node:util");

async function run() {
  const ui = vscode.window;
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), "ghostcursor-editor-"));
  const file = path.join(dir, "GhostCursor - Bericht.txt");
  const source = vscode.Uri.file(file);
  const body = "Nord +14 MWh, Süd −4 MWh";
  const doc = await vscode.workspace.openTextDocument({
    content: "Start\n\nEigener Text",
    language: "plaintext",
  });
  const editor = await ui.showTextDocument(doc);
  const cursor = (line, column = 0) => {
    editor.selection = new vscode.Selection(line, column, line, column);
  };
  const write = (line, text) =>
    editor.edit((edit) => edit.insert(new vscode.Position(line, 0), text));
  let job;
  try {
    const extension = vscode.extensions.getExtension(
      "henri178.ghostcursor-editor",
    );
    assert(extension);
    await extension.activate();
    const { Transfer } = require(
      path.join(extension.extensionPath, "transfer.js"),
    );
    const commands = await vscode.commands.getCommands();
    for (const action of ["reserve", "reserveAcross", "review", "cancel"])
      assert(commands.includes("ghostcursor." + action));
    console.log("OK Erweiterung aktiv, vier Befehle verfügbar");
    cursor(1);
    let resolve;
    const ready = new Promise((done) => {
      resolve = done;
    });
    job = new Transfer(editor, (t) => {
      if (t.file) resolve();
    });
    job.waitForExport(vscode.Uri.file(dir));
    cursor(2, 4);
    assert(await write(0, "Überschrift\n"));
    assert.equal(job.line, 2);
    console.log("OK Leere Zeile folgt der Bearbeitung");
    const driver = path.join(
      __dirname,
      "bin",
      "Release",
      "net10.0-windows",
      "GhostChecks.exe",
    );
    await promisify(execFile)(driver, ["--editor-sample", dir], {
      windowsHide: true,
      timeout: 15000,
    });
    await Promise.race([
      ready,
      new Promise((_, reject) =>
        setTimeout(() => reject(Error("Export timeout")), 5000),
      ),
    ]);
    assert.equal(job.file, source.fsPath);
    assert.equal(doc.lineAt(2).text, "");
    cursor(3, 4);
    assert.equal(job.preview(), body);
    assert(await job.insert());
    assert.equal(doc.lineAt(2).text, body);
    assert.equal(doc.lineAt(3).text, "Eigener Text");
    assert.equal(editor.selection.active.line, 3);
    assert.equal(editor.selection.active.character, 4);
    await assert.rejects(job.insert());
    console.log("OK Export, Freigabe, Cursor, Einmaligkeit");
    assert(await write(0, "\n"));
    cursor(0);
    job = new Transfer(editor, () => {});
    job.setFile(source);
    assert.throws(() => job.preview());
    assert(await write(0, "Selbst geschrieben"));
    assert(job.closed);
    await assert.rejects(job.insert());
    assert.equal(doc.lineAt(0).text, "Selbst geschrieben");
    console.log("OK Aktive und inzwischen belegte Zeile gesperrt");
    assert(await write(0, "\n"));
    cursor(0);
    job = new Transfer(editor, () => {});
    job.setFile(source);
    cursor(1);
    job.preview();
    fs.writeFileSync(file, "Ersetzter Entwurf");
    await assert.rejects(job.insert());
    job.stop();
    assert.equal(doc.lineAt(0).text, "");
    console.log("OK Geänderter Export verworfen");
    cursor(0);
    job = new Transfer(editor, () => {});
    job.setFile(source);
    cursor(1);
    job.preview();
    assert(await write(1, "Redaktion "));
    assert(job.closed);
    await assert.rejects(job.insert());
    assert.equal(doc.lineAt(0).text, "");
    console.log("OK Abbruch bei Änderung während der Prüfung");
    cursor(0);
    job = new Transfer(editor, () => {});
    job.setFile(source);
    cursor(1);
    job.preview();
    job.until = Date.now() - 1;
    await assert.rejects(job.insert());
    job.stop();
    assert.equal(doc.lineAt(0).text, "");
    console.log("OK Abgelaufene Freigabe gesperrt");
    cursor(0);
    job = new Transfer(editor, () => {});
    job.waitForExport(vscode.Uri.file(dir));
    assert(!job.file);
    job.stop();
    await assert.rejects(job.insert());
    console.log("OK Bereits vorhandener Export ignoriert und Abbruch beachtet");
    cursor(0);
    job = new Transfer(editor, () => {});
    job.setFile(source);
    const next = await vscode.workspace.openTextDocument({
      content: "Anderes Dokument",
    });
    await ui.showTextDocument(next);
    assert(job.closed);
    await assert.rejects(job.insert());
    assert.equal(doc.lineAt(0).text, "");
    assert.equal(next.getText(), "Anderes Dokument");
    console.log("OK Editorwechsel stoppt die Übergabe");
    const original = await ui.showTextDocument(doc);
    original.selection = new vscode.Selection(0, 0, 0, 0);
    job = new Transfer(original, () => {}, true);
    job.setFile(source);
    const alternate = await ui.showTextDocument(next);
    assert(!job.closed);
    assert.throws(() => job.preview());
    assert(
      await alternate.edit((edit) =>
        edit.insert(new vscode.Position(0, 0), "Eigene Ergänzung\n\n"),
      ),
    );
    alternate.selection = new vscode.Selection(1, 0, 1, 0);
    const second = new Transfer(alternate, () => {}, true);
    try {
      second.setFile(source);
      const back = await ui.showTextDocument(doc);
      back.selection = new vscode.Selection(1, 0, 1, 0);
      assert(!second.closed && !job.closed);
      assert.equal(job.preview(), "Ersetzter Entwurf");
      assert(await job.insert());
      assert.equal(doc.lineAt(0).text, "Ersetzter Entwurf");
      assert.equal(
        next.getText().replaceAll("\r\n", "\n"),
        "Eigene Ergänzung\n\nAnderes Dokument",
      );
      console.log(
        "OK Zwei Dokumente vorgemerkt, nur im geprüften Tab geschrieben",
      );
      const secondEditor = await ui.showTextDocument(next);
      secondEditor.selection = new vscode.Selection(2, 0, 2, 0);
      second.preview();
      await ui.showTextDocument(doc);
      assert(second.closed);
      await assert.rejects(second.insert());
      assert.equal(next.lineAt(1).text, "");
      console.log(
        "OK Wechsel während der Vorschau entwertet auch die zweite Freigabe",
      );
    } finally {
      second.stop();
    }
  } finally {
    job?.stop();
    if (fs.existsSync(file)) fs.unlinkSync(file);
    fs.rmdirSync(dir);
  }
}
module.exports = { run };
