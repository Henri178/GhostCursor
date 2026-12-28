// Runs in the extension's isolated world in the top document. Keep the
// actual DOM node in this closure. Never reacquire a field by name or ID.
(() => {
  globalThis.ghostCursorField?.cancel();
  const field = document.activeElement;
  const plain = field instanceof HTMLDivElement;
  if (
    window !== top ||
    !isSecureContext ||
    (!plain && !(field instanceof HTMLTextAreaElement)) ||
    document.hidden
  )
    return null;
  const origin = location.origin;
  const url = location.href;
  // Named form controls can shadow even inherited DOM properties. Walk
  // the actual parent chain when examining or observing the target.
  const parentOf = Object.getOwnPropertyDescriptor(
    Node.prototype,
    "parentNode",
  ).get;
  const owner = () => (plain ? field.closest("form") : field.form);
  const form = owner();
  const original = field.firstChild;
  const names = field.getAttribute("aria-labelledby")?.trim().split(/\s+/);
  const labels = names?.map((id) => document.getElementById(id));
  const associated = field.labels?.[0];
  function label() {
    if (
      names &&
      (names.length > 5 ||
        new Set(names).size !== names.length ||
        names.some(
          (id, i) =>
            !id ||
            !labels[i] ||
            document.getElementById(id) !== labels[i] ||
            labels[i].contains(field) ||
            document.querySelectorAll("#" + CSS.escape(id)).length !== 1,
        ))
    )
      return "";
    if (associated !== field.labels?.[0]) return "";
    const name = labels
      ? labels.map((node) => node.textContent).join(" ")
      : field.getAttribute("aria-label") ||
        associated?.textContent ||
        field.placeholder ||
        "";
    return name.trim().replace(/\s+/g, " ");
  }
  // Rich text and third-party editor models cannot safely be treated as a
  // plain value. Only accept an explicit, empty browser-native editing host.
  function empty() {
    if (!plain) return field.value === "" && field.defaultValue === "";
    return (
      field.contentEditable === "plaintext-only" &&
      field.isContentEditable &&
      field.getAttribute("role") === "textbox" &&
      field.getAttribute("aria-multiline") === "true" &&
      !field.matches("[form],[is]") &&
      !field.shadowRoot &&
      !field.editContext &&
      ["pre", "pre-wrap", "break-spaces"].includes(
        getComputedStyle(field).whiteSpace,
      ) &&
      field.firstChild === original &&
      (!original ||
        (original instanceof HTMLBRElement &&
          !original.attributes.length &&
          !original.hasChildNodes() &&
          !original.nextSibling))
    );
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
      field.getAttribute("name"),
      field.getAttribute("aria-labelledby"),
      field.getAttribute("aria-label"),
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
      document.activeElement !== field ||
      document.designMode !== "off" ||
      field.ownerDocument !== document ||
      field.parentElement?.closest("[contenteditable]") ||
      owner() !== form ||
      location.href !== url ||
      !empty() ||
      field.matches(":disabled, [disabled], [readonly], [is]") ||
      field.closest(
        "[hidden],[inert],fieldset[disabled],[aria-hidden=true i],[aria-disabled=true i],[aria-readonly=true i]",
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
        [
          label(),
          field.id,
          field.getAttribute("name"),
          field.placeholder,
          field.getAttribute("aria-placeholder"),
        ]
          .join(" ")
          .replaceAll("_", " "),
      ) ||
      action().origin !== origin ||
      action().username ||
      action().password ||
      getComputedStyle(field).webkitTextSecurity !== "none" ||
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
    for (let n = field; n instanceof Element; n = parentOf.call(n)) {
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
        record.type === "characterData" ||
        record.target === field ||
        field.contains(record.target) ||
        [...record.removedNodes].some((node) => ancestors.has(node)),
    );
  }
  const observer = new MutationObserver((records) => {
    if (changed(records)) cancel();
  });
  const captions = new MutationObserver(cancel);
  for (const node of new Set([...(labels || []), associated].filter(Boolean)))
    captions.observe(node, {
      childList: true,
      characterData: true,
      subtree: true,
      attributes: true,
      attributeFilter: ["id", "for", "hidden", "aria-hidden"],
    });
  const restrictions = [
    "hidden",
    "inert",
    "contenteditable",
    "disabled",
    "readonly",
    "aria-hidden",
    "aria-disabled",
    "aria-readonly",
  ];
  const formAttributes = [...restrictions, "action", "method", "target", "id"];
  // Watch removal of this exact path without observing unrelated subtrees.
  for (let n = field; n; n = parentOf.call(n)) {
    ancestors.add(n);
    observer.observe(n, {
      childList: true,
      ...(n === field
        ? { attributes: true, subtree: true, characterData: true }
        : n instanceof Element
          ? {
              attributes: true,
              attributeFilter: n === form ? formAttributes : restrictions,
            }
          : {}),
    });
  }
  if (form && !ancestors.has(form)) {
    ancestors.add(form);
    observer.observe(form, {
      attributes: true,
      attributeFilter: formAttributes,
    });
    const parent = parentOf.call(form);
    if (parent && !ancestors.has(parent))
      observer.observe(parent, { childList: true });
  }
  const timer = setTimeout(cancel, 120000);
  function cancel() {
    clearTimeout(timer);
    controller.abort();
    observer.disconnect();
    captions.disconnect();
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
  if (form)
    for (const event of ["reset", "submit"])
      EventTarget.prototype.addEventListener.call(form, event, cancel, opts);
  async function commit(text) {
    const stale =
      changed(observer.takeRecords()) || captions.takeRecords().length > 0;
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
    // Nothing from the file is parsed as markup. Never emulate typing,
    // move a selection or retry a write after the site's input handlers.
    const node = plain ? document.createTextNode(text) : null;
    if (plain) field.replaceChildren(node);
    else field.value = text;
    field.dispatchEvent(new Event("input", { bubbles: true, composed: true }));
    // Controlled forms can reset their value on the next render. Observe
    // once after input handlers and queued work, never write a second time.
    await new Promise((resolve) => setTimeout(resolve, 80));
    return field.isConnected &&
      (plain
        ? field.firstChild === node &&
          !node.nextSibling &&
          node.data === text &&
          field.contentEditable === "plaintext-only" &&
          field.isContentEditable
        : field.value === text) &&
      location.href === url &&
      owner() === form &&
      describe() === signature
      ? "inserted"
      : "inspect";
  }
  globalThis.ghostCursorField = { key, commit, cancel };
  return {
    key,
    origin,
    label: label(),
    kind: plain ? "Nur-Text-Editor" : "Mehrzeiliges Textfeld",
    expires,
  };
})();
