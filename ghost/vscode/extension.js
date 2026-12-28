const vscode = require("vscode");
const { Transfer } = require("./transfer");

// Pickers may stay open while a file arrives, an edit moves the target or
// another command replaces it. The row represents only the displayed job.
async function manageJobs(ui, jobs, confirm) {
  const active = ui.activeTextEditor;
  const rows = [...jobs.values()]
    .filter((job) => !job.closed)
    .map((job) => ({
      label: job.document.fileName,
      description:
        "Zeile " +
        (job.line + 1) +
        " · " +
        (job.reviewing
          ? "In Prüfung"
          : job.file
            ? "Bereit"
            : "Wartet auf Export"),
      detail: job.file || job.folder,
      job,
      line: job.line,
      file: job.file,
      version: job.version,
      reviewing: job.reviewing,
    }));
  const notice = (text) =>
    ui.setStatusBarMessage("GhostCursor · " + text, 4000);
  if (!rows.length) return notice("Keine offenen Vormerkungen");
  const row = await ui.showQuickPick(rows, {
    title: "GhostCursor · Vormerkungen",
    matchOnDetail: true,
    matchOnDescription: true,
  });
  if (!row || !rows.includes(row)) return;
  const { job } = row;
  const current = () =>
    jobs.get(job.document) === job &&
    !job.closed &&
    Date.now() < job.until &&
    job.line === row.line &&
    job.file === row.file &&
    job.reviewing === row.reviewing &&
    job.version === row.version;
  const stale = () => notice("Vormerkung geändert · Bitte neu auswählen");
  if (!current()) return stale();
  const selected = active?.document === job.document;
  const allowed = () =>
    active &&
    ui.activeTextEditor === active &&
    job.file &&
    !job.reviewing &&
    (selected ? job.editor === active : job.canReviewBeside(active));
  const actions = [];
  if (allowed())
    actions.push({
      label: selected ? "Text prüfen" : "Text im zweiten Editor prüfen",
      action: "review",
    });
  if (!actions.length)
    actions.push({ label: "Zurück zur Arbeit", action: "back" });
  actions.push({ label: "Diese Vormerkung abbrechen", action: "cancel" });
  const action = await ui.showQuickPick(actions, {
    title: row.label + " · Zeile " + (row.line + 1),
    placeHolder:
      actions[0].action === "back"
        ? job.file
          ? "Zum Prüfen das Ziel öffnen und die Zeile verlassen"
          : "Warten auf den nächsten Export"
        : "Aktion wählen",
  });
  if (!action || !actions.includes(action) || action.action === "back") return;
  if (!current()) return stale();
  if (action.action === "cancel") return job.stop("Vormerkung abgebrochen");
  if (!allowed()) return stale();
  return confirm(job, selected ? undefined : active);
}

function activate(context) {
  const ui = vscode.window;
  const status = ui.createStatusBarItem(vscode.StatusBarAlignment.Left, 20);
  const jobs = new Map();
  const current = () => jobs.get(ui.activeTextEditor?.document);
  let choosing;
  const cancel = () => {
    if (choosing && choosing.document === ui.activeTextEditor?.document)
      choosing.stop();
    current()?.stop();
  };
  const besideJobs = (active) =>
    [...jobs.values()].filter(
      (job) => !job.reviewing && job.canReviewBeside(active),
    );
  const refresh = () => {
    const active = current();
    if (
      jobs.size > 1 ||
      (jobs.size && !active && !besideJobs(ui.activeTextEditor).length)
    ) {
      status.command = "ghostcursor.manage";
      status.text =
        "GhostCursor · " +
        jobs.size +
        (jobs.size === 1 ? " Vormerkung" : " Vormerkungen");
      status.tooltip = "Vormerkungen prüfen oder einzeln abbrechen";
      status.show();
    } else if (active) update(active);
    else if (besideJobs(ui.activeTextEditor).length) {
      status.command = "ghostcursor.reviewBeside";
      status.text = "GhostCursor · Zweiten Editor prüfen";
      status.tooltip = "Text und Ziel im anderen sichtbaren Editor prüfen";
      status.show();
    } else status.hide();
  };
  context.subscriptions.push(
    {
      dispose: () => {
        choosing?.stop();
        for (const job of jobs.values()) job.stop();
      },
    },
    ui.onDidChangeActiveTextEditor(refresh),
    ui.onDidChangeVisibleTextEditors(refresh),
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
    if (job !== current() || jobs.size > 1) return refresh();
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
    const previous = current();
    if (choosing || previous?.reviewing) return;
    if (jobs.size >= 4 && !previous) {
      ui.setStatusBarMessage("GhostCursor · Vier Dokumente vorgemerkt", 3500);
      return;
    }
    let job;
    try {
      job = new Transfer(ui.activeTextEditor, update, acrossTabs);
      choosing = job;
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
      if (
        !chosen?.length ||
        job.closed ||
        jobs.get(job.document) !== previous ||
        previous?.reviewing ||
        ui.activeTextEditor?.document !== job.document
      )
        return job.stop();
      if (wait) {
        const folder = chosen[0].fsPath.toLowerCase();
        if (
          [...jobs.values()].some(
            (other) =>
              other !== previous && other.folder === folder && !other.file,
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
      if (job.closed) return;
      previous?.stop();
      jobs.set(job.document, job);
      refresh();
    } catch (error) {
      job?.stop();
      failed(error);
    } finally {
      choosing = undefined;
    }
  }

  async function reviewBeside() {
    const active = ui.activeTextEditor;
    const candidates = besideJobs(active);
    if (!candidates.length) {
      ui.setStatusBarMessage(
        "GhostCursor · Zeile bei Tabwechsel vormerken und beide Dateien nebeneinander öffnen",
        5000,
      );
      return;
    }
    const job =
      candidates.length === 1
        ? candidates[0]
        : (
            await ui.showQuickPick(
              candidates.map((item) => ({
                label: item.document.fileName,
                description: "Zeile " + (item.line + 1),
                detail: item.file,
                job: item,
              })),
              { title: "GhostCursor · Ziel im zweiten Editor auswählen" },
            )
          )?.job;
    if (job && active === ui.activeTextEditor && jobs.get(job.document) === job)
      return confirm(job, active);
  }

  async function confirm(job, beside) {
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
      const body = beside ? job.previewBeside(beside) : job.preview();
      const yes = beside ? "Im anderen Editor einfügen" : "Text einfügen";
      const decision = await ui.showInformationMessage(
        (beside ? "Im anderen Editor in Zeile " : "In Zeile ") +
          (job.line + 1) +
          " einfügen?",
        {
          modal: true,
          detail: job.document.fileName + "\n\nAus " + job.file + "\n\n" + body,
        },
        yes,
      );
      if (
        decision !== yes ||
        jobs.get(job.document) !== job ||
        (beside ? beside !== ui.activeTextEditor : job !== current())
      )
        return job.stop();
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
    review: () => confirm(current()),
    reviewBeside,
    manage: () => manageJobs(ui, jobs, confirm),
    cancel,
  }))
    context.subscriptions.push(
      vscode.commands.registerCommand("ghostcursor." + command, handler),
    );
}

module.exports = { activate, manageJobs };
