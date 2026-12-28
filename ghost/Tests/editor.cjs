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
    const { manageJobs } = require(
      path.join(extension.extensionPath, "extension.js"),
    );
    const commands = await vscode.commands.getCommands();
    for (const action of [
      "reserve",
      "reserveAcross",
      "review",
      "reviewBeside",
      "manage",
      "cancel",
    ])
      assert(commands.includes("ghostcursor." + action));
    await vscode.commands.executeCommand("ghostcursor.manage");
    console.log("OK Erweiterung aktiv, sechs Befehle verfügbar");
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
    // Two visible editor groups, with the insertion in the inactive one.
    const targetDoc = await vscode.workspace.openTextDocument({
      content: "Jahresvergleich\n\nNotizen",
      language: "plaintext",
    });
    const target = await ui.showTextDocument(targetDoc, vscode.ViewColumn.One);
    const mark = (across = true) => {
      target.selection = new vscode.Selection(1, 0, 1, 0);
      job = new Transfer(target, () => {}, across);
      job.setFile(source);
      target.selection = new vscode.Selection(2, 1, 2, 1);
    };
    fs.writeFileSync(file, body);
    mark();
    const work = await ui.showTextDocument(next, vscode.ViewColumn.Beside);
    assert.equal(ui.activeTextEditor, work);
    assert(ui.visibleTextEditors.includes(target));
    assert.throws(() => job.preview());
    assert.equal(job.previewBeside(work), body);
    assert(
      await work.edit((b) => b.insert(new vscode.Position(0, 0), "Parallel ")),
    );
    work.selection = new vscode.Selection(0, 2, 0, 7);
    const before = next.getText();
    const version = next.version;
    const selection = work.selection;
    assert(await job.insert());
    assert.equal(ui.activeTextEditor, work);
    assert.equal(next.getText(), before);
    assert.equal(next.version, version);
    assert(work.selection.isEqual(selection));
    assert.equal(targetDoc.lineAt(1).text, body);
    assert.equal(targetDoc.lineAt(2).text, "Notizen");
    assert.equal(target.selection.active.line, 2);
    await assert.rejects(job.insert());
    console.log(
      "OK Bericht im zweiten Editor, aktiver Text und Auswahl unverändert",
    );
    const returnToTarget = async () => {
      const active = await ui.showTextDocument(
        targetDoc,
        vscode.ViewColumn.One,
      );
      assert.equal(active, target);
    };
    const returnToWork = async () => {
      const active = await ui.showTextDocument(next, work.viewColumn);
      assert.equal(active, work);
    };
    await returnToTarget();
    assert(await target.edit((b) => b.delete(targetDoc.lineAt(1).range)));
    mark(false);
    await returnToWork();
    assert(job.closed);
    assert.throws(() => job.previewBeside(work));
    console.log("OK Normale Vormerkung erlaubt keine Einfügung nebenan");
    await returnToTarget();
    mark();
    await returnToWork();
    assert.throws(() => job.previewBeside(target));
    assert.equal(job.previewBeside(work), body);
    await returnToTarget();
    await returnToWork();
    assert(job.closed);
    await assert.rejects(job.insert());
    assert.equal(targetDoc.lineAt(1).text, "");
    console.log("OK Wechsel zum Ziel und zurück verwirft die Prüfung");
    await returnToTarget();
    mark();
    await returnToWork();
    job.previewBeside(work);
    assert(
      await target.edit((b) => b.insert(new vscode.Position(1, 0), "Manuell")),
    );
    assert(job.closed);
    await assert.rejects(job.insert());
    assert.equal(targetDoc.lineAt(1).text, "Manuell");
    assert.equal(next.getText(), before);
    console.log("OK Belegte Zeile im anderen Editor bleibt erhalten");
    await returnToTarget();
    assert(await target.edit((b) => b.delete(targetDoc.lineAt(1).range)));
    mark();
    await returnToWork();
    job.previewBeside(work);
    fs.writeFileSync(file, "Geändert");
    await assert.rejects(job.insert());
    job.stop();
    assert.equal(targetDoc.lineAt(1).text, "");
    console.log("OK Geänderter Export für den zweiten Editor abgelehnt");
    await returnToTarget();
    mark();
    await returnToWork();
    job.previewBeside(work);
    const third = await vscode.workspace.openTextDocument({
      content: "Andere Datei",
    });
    await ui.showTextDocument(third, {
      viewColumn: vscode.ViewColumn.One,
      preserveFocus: true,
    });
    assert(job.closed);
    await assert.rejects(job.insert());
    assert.equal(targetDoc.lineAt(1).text, "");
    assert.equal(third.getText(), "Andere Datei");
    console.log("OK Verdecktes Ziel beendet die Prüfung");

    // The documents and anchors are real. Replace only the two picker
    // responses so no simulated system keystrokes or approvals are needed.
    const live = new Map();
    const stopOnly = () => assert.fail("Kein Textauftrag beim Abbrechen");
    const reservations = [];
    try {
      for (let i = 0; i < 4; i++) {
        const sample = await vscode.workspace.openTextDocument({
          content: "Ort " + i + "\n\nArbeitsstand",
          language: "plaintext",
        });
        const view = await ui.showTextDocument(sample, { preview: false });
        view.selection = new vscode.Selection(1, 0, 1, 0);
        const queued = new Transfer(
          view,
          (item) => {
            if (item.closed) live.delete(item.document);
          },
          true,
        );
        queued.setFile(source);
        live.set(sample, queued);
        reservations.push(queued);
      }
      const current = ui.activeTextEditor;
      const before = current.document.getText();
      const selection = current.selection;
      let step = 0;
      const chooser = {
        get activeTextEditor() {
          return ui.activeTextEditor;
        },
        showQuickPick: async (rows) => {
          if (step++ === 0) {
            assert.equal(rows.length, 4);
            assert.equal(rows[1].label, reservations[1].document.fileName);
            return rows[1];
          }
          return rows.find((row) => row.action === "cancel");
        },
        setStatusBarMessage: () => {},
      };
      await manageJobs(chooser, live, stopOnly);
      assert.equal(live.size, 3);
      assert.deepEqual(
        reservations.map((item) => !!item.closed),
        [false, true, false, false],
      );
      assert.equal(ui.activeTextEditor, current);
      assert.equal(current.document.getText(), before);
      assert(current.selection.isEqual(selection));
      console.log(
        "OK Vier echte Dokumente, nur die zweite Vormerkung verworfen, aktiver Editor bleibt stehen",
      );
      let changed = false;
      await manageJobs(
        {
          ...chooser,
          activeTextEditor: current,
          showQuickPick: async (rows) => {
            assert(
              await current.edit((edit) =>
                edit.insert(new vscode.Position(0, 0), "Zusatz\n"),
              ),
            );
            return rows.at(-1);
          },
          setStatusBarMessage: () => {
            changed = true;
          },
        },
        live,
        stopOnly,
      );
      assert(changed && live.size === 3);
      assert.equal(reservations[3].line, 2);
      assert.equal(current.document.lineAt(2).text, "");
      console.log(
        "OK Änderung während der Auswahl sperrt die alte Zeile und erhält die neue Position",
      );
    } finally {
      for (const item of reservations) item.stop();
    }

    // Exercise two real files, including edits sent to both groups in the
    // same turn. Nothing is saved by the transfer itself.
    const report = path.join(dir, "Auswertung.txt");
    const notes = path.join(dir, "Redaktion.txt");
    const originalReport = "Ertrag 2025\n\nQuelle";
    const originalNotes = "Eigene Notizen";
    fs.writeFileSync(report, originalReport);
    fs.writeFileSync(notes, originalNotes);
    try {
      fs.writeFileSync(file, body);
      const left = await ui.showTextDocument(vscode.Uri.file(report), {
        viewColumn: vscode.ViewColumn.One,
        preview: false,
      });
      left.selection = new vscode.Selection(1, 0, 1, 0);
      job = new Transfer(left, () => {}, true);
      job.setFile(source);
      left.selection = new vscode.Selection(2, 0, 2, 0);
      const right = await ui.showTextDocument(vscode.Uri.file(notes), {
        viewColumn: work.viewColumn,
        preview: false,
      });
      assert.equal(job.previewBeside(right), body);
      const [manual, generated] = await Promise.all([
        right.edit((b) =>
          b.insert(right.document.lineAt(0).range.end, " zum Testpark"),
        ),
        job.insert(),
      ]);
      assert(manual && generated);
      assert.equal(ui.activeTextEditor, right);
      assert.equal(right.document.getText(), originalNotes + " zum Testpark");
      assert.equal(
        left.document.getText().replaceAll("\r\n", "\n"),
        "Ertrag 2025\n" + body + "\nQuelle",
      );
      assert.equal(fs.readFileSync(report, "utf8"), originalReport);
      assert.equal(fs.readFileSync(notes, "utf8"), originalNotes);
      console.log(
        "OK Zwei lokale Dateien gleichzeitig bearbeitet, kein automatisches Speichern",
      );
      // Saving is a separate test action, never a side effect of insertion.
      assert(await left.document.save());
      assert(await right.document.save());
      const saved = new Set([
        left.document.uri.toString(),
        right.document.uri.toString(),
      ]);
      const tabs = ui.tabGroups.all
        .flatMap((group) => group.tabs)
        .filter(
          (tab) =>
            tab.input instanceof vscode.TabInputText &&
            saved.has(tab.input.uri.toString()),
        );
      assert.equal(tabs.length, 2);
      assert(await ui.tabGroups.close(tabs));
      assert.equal(
        fs.readFileSync(report, "utf8").replaceAll("\r\n", "\n"),
        "Ertrag 2025\n" + body + "\nQuelle",
      );
      assert.equal(
        fs.readFileSync(notes, "utf8"),
        originalNotes + " zum Testpark",
      );
      console.log("OK Nach getrenntem Speichern beide Dateien erneut gelesen");
    } finally {
      fs.unlinkSync(report);
      fs.unlinkSync(notes);
    }
  } finally {
    job?.stop();
    if (fs.existsSync(file)) fs.unlinkSync(file);
    // VS Code can release its directory watcher just after the tabs close.
    for (let attempt = 0; ; attempt++) {
      try {
        await fs.promises.rmdir(dir);
        break;
      } catch (error) {
        if (error.code !== "EBUSY" || attempt >= 40) throw error;
        await new Promise((done) => setTimeout(done, 125));
      }
    }
  }
}
module.exports = { run };
