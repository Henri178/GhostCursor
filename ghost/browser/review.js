"use strict";
const el = (id) => document.getElementById(id);
const file = el("source"),
  submit = el("insert"),
  mode = el("switch");
let binding,
  review,
  snapshot,
  version = 0,
  phase = "start",
  deadline = 0,
  timer,
  switchTimer,
  confirmationTimer;
function status(text) {
  el("status").textContent = text;
}
function button() {
  submit.textContent = mode.checked
    ? "Für Fensterwechsel freigeben"
    : "Im Hintergrund einfügen";
}
function finish(state, title, message) {
  ++version;
  clearInterval(timer);
  clearTimeout(switchTimer);
  clearTimeout(confirmationTimer);
  chrome.windows.onFocusChanged.removeListener(onFocus);
  window.removeEventListener("blur", onBlur);
  window.removeEventListener("focus", onReturn);
  chrome.tabs.onActivated.removeListener(onTab);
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
  snapshot = binding = null;
  file.value = "";
  el("length").textContent =
    el("filename").textContent =
    el("preview").textContent =
    el("site").textContent =
    el("field").textContent =
      "";
  el("time").hidden = el("review").hidden = true;
  el("title").textContent = title;
  status(message);
}
function stop(reason = "field") {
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
  if (
    !text.trim() ||
    text.length > 4000 ||
    /[\u0000-\u0008\u000b\u000c\u000e-\u001f\u007f\u202a-\u202e\u2066-\u2069]/u.test(
      text,
    )
  )
    throw Error();
  return text;
}
async function choose() {
  if (phase !== "review") return;
  const n = ++version;
  snapshot = null;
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
    snapshot = { source, body };
    el("preview").textContent = body;
    el("preview").className = "ready";
    el("length").textContent = body.length + " Zeichen";
    el("filename").textContent = source.name;
    el("pick").textContent = "Datei wechseln";
    submit.disabled = false;
    status("Vergleiche Text und Ziel. Nur dieses Feld erhält den Entwurf.");
  } catch {
    if (n !== version) return;
    file.value = "";
    el("preview").textContent = "Kein lesbarer Entwurf ausgewählt.";
    status(
      "Bitte wähle eine lesbare UTF-8-Datei mit der Endung .txt und höchstens 4.000 Zeichen.",
    );
  }
}
function onTab(info) {
  if (
    binding &&
    info.windowId === binding.windowId &&
    info.tabId !== review.id &&
    phase !== "writing"
  )
    stop("tab");
}
function onFocus(id) {
  if (phase === "switching" && id === binding.windowId) return stop("focus");
  if (phase === "armed" && id !== binding.windowId) onBlur();
}
function onReturn() {
  if ((phase === "switching" || phase === "checking") && mode.checked)
    stop("focus");
}
async function onBlur() {
  if (phase !== "armed") return;
  const n = version;
  // On Windows a native app can receive focus without a windows event.
  // A blur inside Chrome (e.g. the address bar) is not a window switch.
  const win = await chrome.windows.get(binding.windowId).catch(() => null);
  if (n !== version || phase !== "armed") return;
  if (!win) return stop("unavailable");
  if (!win.focused && !document.hasFocus()) {
    phase = "switching";
    // Let the new foreground settle. A quick switch back revokes approval.
    switchTimer = setTimeout(() => {
      if (n === version && phase === "switching") void commit(true);
    }, 500);
  }
}
async function commit(afterSwitch) {
  if (phase !== (afterSwitch ? "switching" : "review") || !snapshot) return;
  phase = "checking";
  file.disabled = mode.disabled = submit.disabled = true;
  const n = version;
  const { source, body } = snapshot;
  const { tabId, windowId, documentId, key } = binding;
  try {
    const fresh = await read(source).catch(() => null);
    if (n !== version) return;
    if (fresh !== body) return stop("file");
    const [target, controller, win] = await Promise.all([
      chrome.tabs.get(tabId),
      chrome.tabs.getCurrent(),
      chrome.windows.get(windowId),
    ]);
    if (n !== version) return;
    if (Date.now() >= deadline) return stop("expired");
    if (
      win.state === "minimized" ||
      document.hidden ||
      win.focused === afterSwitch ||
      document.hasFocus() === afterSwitch
    )
      return stop("focus");
    if (
      !controller?.active ||
      controller.windowId !== windowId ||
      controller.id !== review.id ||
      target.windowId !== windowId ||
      target.active ||
      target.discarded ||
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
      func: (expected, text, until) => {
        const slot = globalThis.ghostCursorField;
        if (Date.now() >= until) return "expired";
        if (!slot || slot.key !== expected) return "revoked";
        return slot.commit(text);
      },
      args: [key, body, until],
    });
    if (n !== version) return;
    if (response?.documentId === documentId && response.result === "inserted")
      return finish(
        "done",
        "Text eingefügt",
        "Der Text steht im anderen Tab. GhostCursor hat das Formular nicht abgeschickt. Prüfe die Seite vor weiteren Schritten.",
      );
    if (
      ["field", "visible", "expired", "length", "revoked"].includes(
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
    submit.disabled
  )
    return;
  if (Date.now() >= deadline) return stop("expired");
  if (!mode.checked) return void commit(false);
  phase = "armed";
  file.disabled = mode.disabled = submit.disabled = true;
  deadline = Math.min(deadline, Date.now() + 12000);
  tick();
  status(
    "Wechsle jetzt in ein anderes Fenster. Bis dahin kannst du abbrechen. Lass diesen Tab geöffnet.",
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
  chrome.windows.onFocusChanged.addListener(onFocus);
  window.addEventListener("blur", onBlur);
  window.addEventListener("focus", onReturn);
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
  el("site").textContent = binding.origin;
  file.addEventListener("change", choose);
  mode.addEventListener("change", button);
  submit.addEventListener("click", approve);
  el("cancel").addEventListener("click", () => {
    if (phase !== "writing")
      finish(
        "cancelled",
        "Abgebrochen",
        "Es wurde kein Text eingefügt. Du kannst diesen Tab schließen.",
      );
  });
  el("review").hidden = el("time").hidden = false;
  status("Wähle den Entwurf für das vorgemerkte Feld.");
  tick();
  timer = setInterval(tick, 250);
}
init().catch(() =>
  finish(
    "blocked",
    "Kein freies Textfeld",
    "Klicke auf einer HTTPS-Seite in ein leeres, beschriftetes mehrzeiliges Textfeld. Öffne GhostCursor dann über das Erweiterungssymbol.",
  ),
);
