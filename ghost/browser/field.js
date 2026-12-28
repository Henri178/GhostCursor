// Runs in the extension's isolated world in the top document. Keep the
// actual DOM node in this closure. Never reacquire a field by name or ID.
(() => {
  globalThis.ghostCursorField?.cancel();
  const field = document.activeElement;
  if (
    window !== top ||
    !isSecureContext ||
    !(field instanceof HTMLTextAreaElement) ||
    document.hidden
  )
    return null;
  const origin = location.origin;
  const url = location.href;
  const form = field.form;
  function label() {
    const ids = field.getAttribute("aria-labelledby")?.trim();
    const name = ids
      ? ids
          .split(/\s+/)
          .slice(0, 5)
          .map((id) => document.getElementById(id)?.textContent)
          .join(" ")
      : field.getAttribute("aria-label") ||
        field.labels?.[0]?.textContent ||
        field.placeholder ||
        "";
    return name.trim().replace(/\s+/g, " ");
  }
  // Form controls named "action", "method" etc. can shadow form properties.
  const attr = (name) =>
    form ? Element.prototype.getAttribute.call(form, name) : null;
  const action = () =>
    new URL(attr("action") || location.href, document.baseURI);
  const describe = () =>
    JSON.stringify([
      label(),
      field.id,
      field.name,
      field.placeholder,
      field.getAttribute("autocomplete"),
      field.maxLength,
      field.minLength,
      action().href,
      attr("method"),
      attr("target"),
      attr("id"),
    ]);
  const signature = describe();
  const sensitive =
    /(pass(?:word|wort|phrase|code)|\bpass\b|geheim|secret|\bpin\b|token|\botp\b|one.time|kennwort|kreditkarte|credit.card|cvv|private.key|api.key|seed.phrase|recovery.code|wiederherstellungscode)/i;
  function protectedForm() {
    if (!form) return false;
    for (const control of document.querySelectorAll(
      'input[type="password" i], [autocomplete~="one-time-code" i], [autocomplete~="cc-number" i], [autocomplete~="cc-csc" i]',
    ))
      if (control.form === form) return true;
    return false;
  }
  function eligible() {
    if (
      !field.isConnected ||
      field.ownerDocument !== document ||
      field.form !== form ||
      location.href !== url ||
      field.value !== "" ||
      field.defaultValue !== "" ||
      field.matches(":disabled, [readonly]") ||
      field.closest(
        "[hidden],[inert],[aria-hidden=true],[aria-disabled=true],[aria-readonly=true]",
      ) ||
      (field.getAttribute("role") &&
        field.getAttribute("role") !== "textbox") ||
      !["", "off", "on"].includes(
        (field.getAttribute("autocomplete") || "").trim().toLowerCase(),
      ) ||
      !label() ||
      label().length > 120 ||
      /[\u0000-\u001f\u007f\u202a-\u202e\u2066-\u2069]/u.test(label()) ||
      sensitive.test(
        [label(), field.id, field.name, field.placeholder]
          .join(" ")
          .replaceAll("_", " "),
      ) ||
      action().origin !== origin ||
      protectedForm() ||
      describe() !== signature
    )
      return false;
    const rect = field.getBoundingClientRect();
    const x = rect.left + rect.width / 2,
      y = rect.top + rect.height / 2;
    if (
      rect.width < 24 ||
      rect.height < 16 ||
      document.elementFromPoint(x, y) !== field
    )
      return false;
    for (let n = field; n; n = n.parentElement) {
      const style = getComputedStyle(n);
      if (
        style.visibility !== "visible" ||
        Number(style.opacity) < 0.1 ||
        style.contentVisibility === "hidden"
      )
        return false;
    }
    return true;
  }
  if (!eligible()) return null;

  const key = crypto.randomUUID();
  const expires = Date.now() + 120000;
  const start = performance.now();
  const controller = new AbortController();
  const opts = { capture: true, signal: controller.signal };
  const ancestors = new Set();
  function changed(entries) {
    return entries.some(
      (record) =>
        record.type === "attributes" ||
        [...record.removedNodes].some((node) => ancestors.has(node)),
    );
  }
  const observer = new MutationObserver((records) => {
    if (changed(records)) cancel();
  });
  // Watch removal of this exact path without observing unrelated subtrees.
  for (let n = field; n; n = n.parentNode) {
    ancestors.add(n);
    observer.observe(n, {
      childList: true,
      ...(n === field
        ? { attributes: true }
        : n === form
          ? {
              attributes: true,
              attributeFilter: ["action", "method", "target", "id"],
            }
          : {}),
    });
  }
  if (form && !ancestors.has(form)) {
    ancestors.add(form);
    observer.observe(form, {
      attributes: true,
      attributeFilter: ["action", "method", "target", "id"],
    });
    if (form.parentNode && !ancestors.has(form.parentNode))
      observer.observe(form.parentNode, { childList: true });
  }
  const timer = setTimeout(cancel, 120000);
  function cancel() {
    clearTimeout(timer);
    controller.abort();
    observer.disconnect();
    if (globalThis.ghostCursorField?.key === key)
      delete globalThis.ghostCursorField;
  }
  for (const event of [
    "beforeinput",
    "input",
    "change",
    "compositionstart",
    "paste",
    "drop",
    "pointerdown",
  ])
    field.addEventListener(event, cancel, opts);
  for (const event of ["pagehide", "hashchange", "popstate"])
    window.addEventListener(event, cancel, opts);
  window.navigation?.addEventListener("navigate", cancel, opts);
  document.addEventListener(
    "visibilitychange",
    () => {
      if (!document.hidden) cancel();
    },
    opts,
  );
  form?.addEventListener("reset", cancel, opts);
  form?.addEventListener("submit", cancel, opts);
  async function commit(text) {
    const stale = changed(observer.takeRecords());
    cancel();
    if (Date.now() >= expires || performance.now() - start >= 120000)
      return "expired";
    if (!document.hidden || document.hasFocus()) return "visible";
    if (stale || !eligible()) return "field";
    if (
      typeof text !== "string" ||
      !text.trim() ||
      text.length > 4000 ||
      (field.maxLength >= 0 && text.length > field.maxLength) ||
      (field.minLength > 0 && text.length < field.minLength)
    )
      return "length";
    // One native value update and one input notification. Do not retry if
    // the site's own input handler changes the document, value or focus.
    field.value = text;
    field.dispatchEvent(new Event("input", { bubbles: true, composed: true }));
    // Controlled forms can reset their value on the next render. Observe
    // once after input handlers and queued work, never write a second time.
    await new Promise((resolve) => setTimeout(resolve, 80));
    return field.isConnected &&
      field.value === text &&
      location.href === url &&
      field.form === form &&
      describe() === signature
      ? "inserted"
      : "inspect";
  }
  globalThis.ghostCursorField = { key, commit, cancel };
  return { key, origin, label: label(), expires };
})();
