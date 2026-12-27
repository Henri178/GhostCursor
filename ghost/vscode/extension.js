const vscode = require("vscode");
const { Transfer } = require("./transfer");

function activate(context) {
  const ui = vscode.window;
  const status = ui.createStatusBarItem(vscode.StatusBarAlignment.Left, 20);
  const jobs = new Map();
  const current = () => jobs.get(ui.activeTextEditor?.document);
  const cancel = () => current()?.stop();
  const refresh = () => {
    const active = current();
    if (active) update(active);
    else status.hide();
  };
  context.subscriptions.push(
    {
      dispose: () => {
        for (const job of jobs.values()) job.stop();
      },
    },
    ui.onDidChangeActiveTextEditor(refresh),
    status,
  );

  function update(job, reason) {
    if (jobs.get(job.document) !== job) return;
    if (job.closed) {
      jobs.delete(job.document);
      refresh();
      if (reason) ui.setStatusBarMessage("GhostCursor · " + reason, 4500);
      return;
    }
    if (job !== current()) return;
    const ready = Boolean(job.file);
    status.command = ready ? "ghostcursor.review" : "ghostcursor.cancel";
    status.text =
      "GhostCursor · Zeile " +
      (job.line + 1) +
      (ready ? " prüfen" : " · Abbrechen");
    status.tooltip = ready
      ? "Text und Ziel prüfen"
      : "Warten auf den nächsten Export abbrechen";
    status.show();
  }

  function failed(error) {
    ui.showWarningMessage(
      error.code
        ? "GhostCursor · Die Datei ist nicht mehr verfügbar."
        : "GhostCursor · " + error.message,
    );
  }

  async function reserve(acrossTabs) {
    cancel();
    if (jobs.size >= 4) {
      ui.setStatusBarMessage("GhostCursor · Vier Dokumente vorgemerkt", 3500);
      return;
    }
    let job;
    try {
      job = new Transfer(ui.activeTextEditor, update, acrossTabs);
      jobs.set(job.document, job);
      const mode = await ui.showQuickPick(
        ["Auf nächsten Export warten", "Textdatei auswählen"],
        {
          title:
            "GhostCursor · Zeile " +
            (job.line + 1) +
            " für zwei Minuten vormerken",
        },
      );
      if (!mode || job.closed) return job.stop();
      const wait = mode === "Auf nächsten Export warten";
      const chosen = await ui.showOpenDialog({
        title: wait
          ? "Ordner für den nächsten Export „GhostCursor - … .txt“"
          : "GhostCursor-Text auswählen",
        openLabel: wait ? "Auf Export warten" : "Vormerken",
        canSelectFolders: wait,
        canSelectFiles: !wait,
        canSelectMany: false,
        filters: wait ? undefined : { Text: ["txt"] },
      });
      if (!chosen?.length || job.closed) return job.stop();
      if (wait) {
        const folder = chosen[0].fsPath.toLowerCase();
        if (
          [...jobs.values()].some(
            (other) => other.folder === folder && !other.file,
          )
        ) {
          job.stop(
            "Hier wartet bereits ein anderes Dokument. Bitte einen eigenen Ordner wählen.",
          );
          return;
        }
        job.folder = folder;
        job.waitForExport(chosen[0]);
      } else job.setFile(chosen[0]);
    } catch (error) {
      job?.stop();
      failed(error);
    }
  }

  async function review() {
    const job = current();
    if (!job?.file) {
      ui.setStatusBarMessage(
        job
          ? "GhostCursor · Warte auf den Export"
          : "GhostCursor · Zuerst eine leere Zeile vormerken",
        3500,
      );
      return;
    }
    if (job.reviewing) return;
    try {
      const body = job.preview();
      const yes = "Text einfügen";
      const decision = await ui.showInformationMessage(
        "In Zeile " + (job.line + 1) + " einfügen?",
        {
          modal: true,
          detail: job.document.fileName + "\n\nAus " + job.file + "\n\n" + body,
        },
        yes,
      );
      if (decision !== yes || job !== current()) return job.stop();
      if (await job.insert())
        ui.setStatusBarMessage("GhostCursor · Eingefügt", 3500);
      else
        ui.showWarningMessage(
          "GhostCursor · Einfügung abgelehnt. Ziel erneut prüfen.",
        );
    } catch (error) {
      if (job.reviewing) job.stop();
      failed(error);
    }
  }

  for (const [command, handler] of Object.entries({
    reserve: () => reserve(false),
    reserveAcross: () => reserve(true),
    review,
    cancel,
  }))
    context.subscriptions.push(
      vscode.commands.registerCommand("ghostcursor." + command, handler),
    );
}

module.exports = { activate };
