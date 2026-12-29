"use strict";
const el = (id) => document.getElementById(id);
const file = el("source"),
  submit = el("insert"),
  keep = el("keep"),
  previewText = el("preview"),
  more = el("more"),
  revision = el("revision"),
  timing = el("timing");
let binding,
  confirmedPosition = false,
  review,
  snapshot,
  workTab,
  approval,
  version = 0,
  phase = "start",
  deadline = 0,
  timer,
  switchTimer,
  confirmationTimer;
function status(text) {
  el("status").textContent = text;
}
function selectedMode() {
  return el("tab").checked ? "tab" : el("switch").checked ? "window" : "now";
}
function needsConfirmation() {
  return binding.line != null || binding.paragraph != null;
}
function atEnd() {
  return (
    previewText.scrollTop + previewText.clientHeight >=
    previewText.scrollHeight - 1
  );
}
function reading() {
  // Measure against the full pane. A button taking up space must not
  // cause its own overflow when the text fits after resizing.
  more.hidden =
    !snapshot ||
    previewText.hidden ||
    previewText.scrollHeight <= el("copy").clientHeight + 1;
  if (!more.hidden)
    more.textContent = atEnd() ? "Zum Anfang ↑" : "Weiterlesen ↓";
}
function advance() {
  if (more.hidden || !snapshot || previewText.hidden) return;
  const overlap = Math.ceil(
    parseFloat(getComputedStyle(previewText).lineHeight),
  );
  previewText.scrollTop = atEnd()
    ? 0
    : previewText.scrollTop + Math.max(1, previewText.clientHeight - overlap);
  reading();
}
const layout = new ResizeObserver(reading);
function button() {
  if (phase !== "review") return;
  submit.disabled =
    !snapshot || (needsConfirmation() && (!confirmedPosition || !keep.checked));
  const mode = selectedMode();
  submit.textContent =
    mode === "tab"
      ? "Für Tabwechsel freigeben"
      : mode === "window"
        ? "Für Fensterwechsel freigeben"
        : "Im Hintergrund einfügen";
  if (snapshot && submit.disabled)
    return status(
      binding.paragraph != null
        ? "Prüfe die Absatznummer. Bestätige, dass dein Text dort ergänzt werden darf."
        : "Prüfe die Zeilennummer. Bestätige, dass dein Text dort ergänzt werden darf.",
    );
  if (snapshot)
    status(
      mode === "tab"
        ? "Wechsle nach der Freigabe innerhalb von zwölf Sekunden in einen anderen Tab. Das Ziel bleibt im Hintergrund."
        : mode === "window"
          ? "Wechsle nach der Freigabe innerhalb von zwölf Sekunden in ein anderes Fenster."
          : "Vergleiche Text und Ziel. Nur dieses Feld erhält den Entwurf.",
    );
}
function finish(state, title, message) {
  ++version;
  clearInterval(timer);
  clearTimeout(switchTimer);
  clearTimeout(confirmationTimer);
  chrome.windows.onFocusChanged.removeListener(onFocus);
  window.removeEventListener("blur", onBlur);
  window.removeEventListener("focus", onReturn);
  window.removeEventListener("keydown", onEscape);
  layout.disconnect();
  more.hidden = true;
  chrome.tabs.onActivated.removeListener(onTab);
  chrome.tabs.onDetached.removeListener(onLost);
  chrome.tabs.onRemoved.removeListener(onLost);
  chrome.tabs.onReplaced.removeListener(onReplaced);
  chrome.tabs.onUpdated.removeListener(onUpdated);
  if (binding && phase !== "writing") {
    const { tabId, documentId, key } = binding;
    // Best-effort cleanup on cancellation. The field also has its own expiry.
    void chrome.scripting
      .executeScript({
        target: { tabId, documentIds: [documentId] },
        func: (expected) => {
          const slot = globalThis.ghostCursorField;
          if (slot?.key === expected) slot.cancel();
        },
        args: [key],
      })
      .catch(() => {});
  }
  document.body.dataset.state = phase = state;
  snapshot = binding = workTab = approval = null;
  revision.value = "";
  confirmedPosition = keep.checked = false;
  el("position").textContent = "";
  file.value = "";
  el("length").textContent =
    el("filename").textContent =
    el("preview").textContent =
    el("site").textContent =
    el("kind").textContent =
    el("field").textContent =
      "";
  el("time").hidden = el("review").hidden = true;
  el("title").textContent = title;
  status(message);
}
function cancel() {
  if (!binding || phase === "writing") return;
  finish(
    "cancelled",
    "Abgebrochen",
    "Es wurde kein Text eingefügt. Du kannst diesen Tab schließen.",
  );
}
function onEscape(event) {
  if (
    event.isTrusted &&
    event.key === "Escape" &&
    !event.isComposing &&
    document.hasFocus() &&
    !document.hidden
  )
    cancel();
}
function stop(reason = "field") {
  if (reason === "veto") {
    document.body.dataset.reason = reason;
    return finish(
      "blocked",
      "Die Seite hat die Eingabe abgelehnt",
      "Die Seite hat den Text bereits zur Prüfung erhalten. Prüfe das Formular, bevor du weiterarbeitest.",
    );
  }
  const messages = {
    expired: "Die Freigabe ist abgelaufen.",
    field: "Das vorgemerkte Feld hat sich geändert oder ist nicht mehr frei.",
    file: "Die gewählte Textdatei hat sich geändert oder ist nicht mehr lesbar.",
    tab: "Der Tab oder das Browserfenster hat sich geändert.",
    focus: "Das Browserfenster hat den erwarteten Fokus nicht mehr.",
    visible: "Das Formular ist wieder im Vordergrund.",
    revoked: "Die Seite hat die Vormerkung verloren.",
    unavailable: "Das Formular ist nicht mehr verfügbar.",
    length: "Der Entwurf passt nicht in das Textfeld.",
  };
  document.body.dataset.reason = reason;
  finish(
    "blocked",
    "Einfügung gestoppt",
    messages[reason] + " Prüfe das Formular und wähle das Feld erneut.",
  );
}
function tick() {
  const seconds = Math.ceil((deadline - Date.now()) / 1000);
  if (seconds <= 0) return stop("expired");
  el("time").textContent =
    "Noch " +
    Math.floor(seconds / 60) +
    ":" +
    String(seconds % 60).padStart(2, "0");
}
function readable(text) {
  return Boolean(
    text.trim() &&
    text.length <= 4000 &&
    !/[\u0000-\u0008\u000b\u000c\u000e-\u001f\u007f\u202a-\u202e\u2066-\u2069]/u.test(
      text,
    ),
  );
}
async function read(source) {
  if (
    !source ||
    !/\.txt$/i.test(source.name) ||
    source.size < 1 ||
    source.size > 16000
  )
    throw Error();
  const bytes = await source.arrayBuffer();
  const text = new TextDecoder("utf-8", { fatal: true })
    .decode(bytes)
    .replace(/\r\n?/g, "\n");
  if (!readable(text)) throw Error();
  return text;
}
function clearPosition() {
  confirmedPosition = keep.checked = false;
  keep.disabled = true;
}
function preview(body) {
  phase = "review";
  snapshot.body = body;
  clearPosition();
  keep.disabled = file.disabled = timing.disabled = false;
  revision.hidden = el("apply").hidden = true;
  revision.value = "";
  el("edit").hidden = el("preview").hidden = false;
  el("preview").textContent = body;
  el("preview").scrollTop = 0;
  el("preview").className = "ready";
  el("reset").textContent = "Original";
  el("reset").hidden = body === snapshot.original;
  el("draft-title").textContent =
    body === snapshot.original ? "Dein Text" : "Deine Fassung";
  el("length").textContent = body.length + " Zeichen";
  button();
  reading();
}
function count() {
  if (phase !== "editing") return;
  const ok = readable(revision.value);
  el("apply").disabled = !ok;
  el("length").textContent = revision.value.length + " / 4.000";
  status(
    ok
      ? "Ändere den Text für diese Einfügung. Die Datei bleibt unverändert."
      : "Bitte verwende lesbaren Text mit 1 bis 4.000 Zeichen.",
  );
}
function canEdit(event) {
  return (
    event.isTrusted &&
    !!snapshot &&
    !document.hidden &&
    document.hasFocus() &&
    Date.now() < deadline
  );
}
function edit(event) {
  if (phase !== "review" || !canEdit(event)) return;
  phase = "editing";
  clearPosition();
  submit.disabled = file.disabled = timing.disabled = true;
  more.hidden = el("edit").hidden = el("preview").hidden = true;
  el("reset").textContent = "Verwerfen";
  el("apply").hidden = el("reset").hidden = revision.hidden = false;
  revision.value = snapshot.body;
  count();
}
function reset(event) {
  if (!canEdit(event)) return;
  if (phase === "editing") preview(snapshot.body);
  else if (phase === "review") preview(snapshot.original);
}
function apply(event) {
  if (phase !== "editing" || !canEdit(event) || !readable(revision.value))
    return;
  preview(revision.value);
}
async function choose() {
  if (phase !== "review") return;
  const n = ++version;
  snapshot = null;
  more.hidden = true;
  clearPosition();
  el("edit").hidden = el("reset").hidden = true;
  el("draft-title").textContent = "Dein Text";
  submit.disabled = true;
  el("pick").textContent = "Textdatei auswählen";
  el("preview").className = "";
  el("length").textContent =
    el("preview").textContent =
    el("filename").textContent =
      "";
  const source = file.files[0];
  try {
    const body = await read(source);
    if (n !== version) return;
    snapshot = { source, original: body };
    el("filename").textContent = source.name;
    el("pick").textContent = "Datei wechseln";
    preview(body);
  } catch {
    if (n !== version) return;
    file.value = "";
    el("preview").textContent = "Kein lesbarer Entwurf ausgewählt.";
    status(
      "Bitte wähle eine lesbare UTF-8-Datei mit der Endung .txt und höchstens 4.000 Zeichen.",
    );
  }
}
function onLost(id) {
  if (
    binding &&
    phase !== "writing" &&
    [review.id, binding.tabId, workTab].includes(id)
  )
    stop("tab");
}
function onReplaced(_next, old) {
  onLost(old);
}
function onUpdated(id, update) {
  if (!binding || (id !== binding.tabId && id !== workTab)) return;
  if (
    update.status === "loading" ||
    update.discarded ||
    update.frozen ||
    Object.hasOwn(update, "url")
  )
    onLost(id);
}
function settle(delay) {
  const n = version;
  phase = "switching";
  switchTimer = setTimeout(() => {
    if (n === version && phase === "switching") void commit();
  }, delay);
}
function onTab(info) {
  if (!binding || info.windowId !== binding.windowId || phase === "writing")
    return;
  if (
    approval === "tab" &&
    phase === "armed" &&
    Number.isInteger(info.tabId) &&
    info.tabId !== binding.tabId &&
    info.tabId !== review.id
  ) {
    // Keep only the activation ID. Never inject into the working tab.
    workTab = info.tabId;
    return settle(1000);
  }
  if (info.tabId !== review.id || workTab != null) stop("tab");
}
function onFocus(id) {
  if (!binding || phase === "writing") return;
  if ((approval === "tab" || approval === "now") && id !== binding.windowId)
    return stop("focus");
  if (
    approval === "window" &&
    (phase === "switching" || phase === "checking") &&
    id === binding.windowId
  )
    return stop("focus");
  if (phase === "armed" && id !== binding.windowId) onBlur();
}
function onReturn() {
  if ((phase === "switching" || phase === "checking") && approval !== "now")
    stop("focus");
}
async function onBlur() {
  if (phase === "checking" && approval === "now") return stop("focus");
  if (phase !== "armed" || approval !== "window") return;
  const n = version;
  // On Windows a native app can receive focus without a windows event.
  // A blur inside Chrome (e.g. the address bar) is not a window switch.
  const win = await chrome.windows.get(binding.windowId).catch(() => null);
  if (n !== version || phase !== "armed") return;
  if (!win) return stop("unavailable");
  if (!win.focused && !document.hasFocus()) {
    // Let the new foreground settle. A quick switch back revokes approval.
    settle(500);
  }
}
async function commit() {
  const afterTab = approval === "tab",
    afterWindow = approval === "window";
  if (phase !== (approval === "now" ? "review" : "switching") || !snapshot)
    return;
  phase = "checking";
  keep.disabled = file.disabled = timing.disabled = submit.disabled = true;
  const n = version;
  const { source, body, original } = snapshot;
  const { tabId, windowId, documentId, key, line, paragraph } = binding;
  try {
    const fresh = await read(source).catch(() => null);
    if (n !== version) return;
    if (fresh !== original || file.files[0] !== source) return stop("file");
    const [target, controller, win, working] = await Promise.all([
      chrome.tabs.get(tabId),
      chrome.tabs.getCurrent(),
      chrome.windows.get(windowId),
      afterTab ? chrome.tabs.get(workTab) : null,
    ]);
    if (n !== version) return;
    if (Date.now() >= deadline) return stop("expired");
    if (
      win.state === "minimized" ||
      document.hidden !== afterTab ||
      win.focused !== !afterWindow ||
      document.hasFocus() !== (approval === "now")
    )
      return stop("focus");
    if (
      !controller ||
      controller.active !== !afterTab ||
      controller.windowId !== windowId ||
      controller.id !== review.id ||
      (afterTab &&
        (!working?.active ||
          working.id !== workTab ||
          working.windowId !== windowId ||
          working.discarded ||
          working.frozen ||
          working.status !== "complete")) ||
      target.windowId !== windowId ||
      target.active ||
      target.discarded ||
      target.frozen ||
      target.pendingUrl ||
      target.status !== "complete"
    )
      return stop("tab");
    phase = "writing";
    clearInterval(timer);
    el("cancel").disabled = true;
    const until = Math.min(deadline, Date.now() + 2000);
    el("time").hidden = true;
    status("Der Browser prüft die Änderung im anderen Tab.");
    confirmationTimer = setTimeout(() => {
      if (n === version && phase === "writing")
        finish(
          "inspect",
          "Bitte prüfe das Formular",
          "Eine Bestätigung ist ausgeblieben. GhostCursor versucht es kein zweites Mal.",
        );
    }, 5000);
    const [response] = await chrome.scripting.executeScript({
      target: { tabId, documentIds: [documentId] },
      func: (expected, text, until, approvedLine, approvedParagraph) => {
        const slot = globalThis.ghostCursorField;
        if (Date.now() >= until) return "expired";
        if (!slot || slot.key !== expected) return "revoked";
        return slot.commit(text, approvedLine, until, approvedParagraph);
      },
      args:
        paragraph != null
          ? [key, body, until, null, paragraph]
          : line == null
            ? [key, body, until]
            : [key, body, until, line],
    });
    if (n !== version) return;
    if (response?.documentId === documentId && response.result === "inserted")
      return finish(
        "done",
        "Text eingefügt",
        "Der Text steht im anderen Tab. GhostCursor hat das Formular nicht abgeschickt. Prüfe die Seite vor weiteren Schritten.",
      );
    if (
      ["field", "visible", "expired", "length", "revoked", "veto"].includes(
        response?.result,
      )
    )
      return stop(response.result);
  } catch {
    if (n !== version) return;
    if (phase !== "writing") return stop("unavailable");
  }
  finish(
    "inspect",
    "Bitte prüfe das Formular",
    "Der Browser hat die Änderung nicht eindeutig bestätigt. GhostCursor versucht es kein zweites Mal.",
  );
}
function approve(event) {
  if (
    !event.isTrusted ||
    !navigator.userActivation.isActive ||
    document.hidden ||
    !document.hasFocus() ||
    phase !== "review" ||
    !snapshot ||
    (needsConfirmation() && (!confirmedPosition || !keep.checked)) ||
    submit.disabled
  )
    return;
  if (Date.now() >= deadline) return stop("expired");
  el("edit").disabled = el("reset").disabled = true;
  approval = selectedMode();
  if (approval === "now") return void commit();
  phase = "armed";
  keep.disabled = file.disabled = timing.disabled = submit.disabled = true;
  deadline = Math.min(deadline, Date.now() + 12000);
  tick();
  status(
    approval === "tab"
      ? "Wechsle jetzt zum Arbeitstab im selben Fenster. Lass Ziel und Prüftab geöffnet. Eine direkte Rückkehr bricht ab."
      : "Wechsle jetzt in ein anderes Fenster. Bis dahin kannst du abbrechen. Lass diesen Tab geöffnet.",
  );
}
async function init() {
  review = await chrome.tabs.getCurrent();
  binding = await chrome.runtime.sendMessage("take");
  history.replaceState(null, "", location.pathname);
  if (
    !binding ||
    !review?.active ||
    binding.windowId !== review.windowId ||
    Date.now() >= binding.expires
  )
    throw Error();
  phase = "review";
  deadline = binding.expires;
  chrome.tabs.onActivated.addListener(onTab);
  chrome.tabs.onDetached.addListener(onLost);
  chrome.tabs.onRemoved.addListener(onLost);
  chrome.tabs.onReplaced.addListener(onReplaced);
  chrome.tabs.onUpdated.addListener(onUpdated);
  chrome.windows.onFocusChanged.addListener(onFocus);
  window.addEventListener("blur", onBlur);
  window.addEventListener("focus", onReturn);
  window.addEventListener("keydown", onEscape);
  window.addEventListener(
    "pagehide",
    () => {
      if (!binding) return;
      if (phase === "writing")
        finish(
          "inspect",
          "Bitte prüfe das Formular",
          "Der Browser hat die Änderung noch nicht bestätigt.",
        );
      else stop("tab");
    },
    { once: true },
  );
  el("field").textContent = binding.label;
  el("kind").textContent = binding.kind;
  el("site").textContent = binding.origin;
  if (needsConfirmation()) {
    const { line, paragraph } = binding;
    if (
      (line != null && paragraph != null) ||
      (line != null &&
        (!Number.isSafeInteger(line) || line < 2 || line > 16000)) ||
      (paragraph != null &&
        (!Number.isSafeInteger(paragraph) || paragraph < 1 || paragraph > 100))
    )
      throw Error();
    el("line-choice").hidden = false;
    el("position").textContent =
      paragraph != null
        ? "Nur in Absatz " +
          paragraph +
          " einfügen. Andere Absätze bleiben erhalten."
        : "Nur in Leerzeile " +
          line +
          " einfügen. Vorhandener Text bleibt stehen.";
    clearPosition();
    keep.addEventListener("change", (event) => {
      if (phase !== "review") return;
      confirmedPosition =
        event.isTrusted &&
        !!snapshot &&
        keep.checked &&
        !document.hidden &&
        document.hasFocus();
      keep.checked = confirmedPosition;
      button();
    });
  }
  file.addEventListener("change", choose);
  more.addEventListener("click", advance);
  previewText.addEventListener("scroll", reading);
  layout.observe(el("copy"));
  el("edit").addEventListener("click", edit);
  el("reset").addEventListener("click", reset);
  el("apply").addEventListener("click", apply);
  revision.addEventListener("input", count);
  timing.addEventListener("change", button);
  submit.addEventListener("click", approve);
  el("cancel").addEventListener("click", cancel);
  el("review").hidden = el("time").hidden = false;
  status("Wähle den Entwurf für das vorgemerkte Feld.");
  tick();
  timer = setInterval(tick, 250);
}
init().catch(() =>
  finish(
    "blocked",
    "Kein freies Textfeld",
    "Klicke auf einer HTTPS-Seite in ein leeres mehrzeiliges Textfeld, eine Leerzeile zwischen zwei Absätzen oder einen leeren Absatz in einem einfachen Editor. Öffne GhostCursor dann über das Erweiterungssymbol.",
  ),
);
