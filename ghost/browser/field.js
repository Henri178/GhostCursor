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
  // A wrapping label's textContent can include the textarea's default
  // content or another field. Never forward editable text as a caption.
  function caption(node) {
    if (!node) return "";
    const walker = document.createTreeWalker(node, NodeFilter.SHOW_TEXT);
    let value = "";
    for (let text = walker.nextNode(); text; text = walker.nextNode()) {
      if (
        !text.parentElement?.closest(
          "textarea,select,option,script,style,[hidden],[aria-hidden=true i],[contenteditable],[role=textbox i]",
        )
      )
        value += text.data;
      if (value.length > 512) return "";
    }
    return value;
  }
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
      ? labels.map(caption).join(" ")
      : field.getAttribute("aria-label") ||
        caption(associated) ||
        field.placeholder ||
        "";
    return name.trim().replace(/\s+/g, " ");
  }
  // Only an interior blank line with the caret on it qualifies. Keep the
  // exact text in this document's isolated world for comparison only.
  let reserved = null;
  if (!plain && field.value !== "") {
    const offset = field.selectionStart;
    const value = field.value;
    if (
      value.length > 16000 ||
      offset !== field.selectionEnd ||
      offset < 1 ||
      value.slice(offset - 1, offset + 1) !== "\n\n" ||
      !value.slice(0, offset).trim() ||
      !value.slice(offset).trim() ||
      /[\u0000-\u0008\u000b\u000c\u000e-\u001f\u007f\u202a-\u202e\u2066-\u2069]/u.test(
        value,
      )
    )
      return null;
    reserved = {
      value,
      offset,
      line: value.slice(0, offset).split("\n").length,
    };
  }
  function vacant() {
    if (reserved)
      return (
        field.value === reserved.value &&
        field.selectionStart === reserved.offset &&
        field.selectionEnd === reserved.offset
      );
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
      !vacant() ||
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
  let announcing = null;
  field.addEventListener(
    "beforeinput",
    (event) => {
      if (event !== announcing) cancel();
    },
    opts,
  );
  for (const event of [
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
  if (reserved) {
    const moved = () => {
      if (!vacant()) cancel();
    };
    field.addEventListener("select", moved, opts);
    document.addEventListener("selectionchange", moved, opts);
  }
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
  function blocked(text, line, until) {
    if (controller.signal.aborted) return "revoked";
    if (
      !Number.isFinite(until) ||
      Date.now() >= Math.min(expires, until) ||
      performance.now() - start >= 120000
    )
      return "expired";
    if (!document.hidden || document.hasFocus()) return "visible";
    if (
      changed(observer.takeRecords()) ||
      captions.takeRecords().length > 0 ||
      !eligible() ||
      (reserved?.line ?? null) !== (line ?? null)
    )
      return "field";
    const existing = reserved?.value.length ?? 0;
    if (
      typeof text !== "string" ||
      !text.trim() ||
      text.length > 4000 ||
      (field.maxLength >= 0 && text.length + existing > field.maxLength) ||
      (field.minLength > 0 && text.length + existing < field.minLength)
    )
      return "length";
  }
  async function commit(text, line, until) {
    if (announcing || controller.signal.aborted) return "revoked";
    const input = {
      bubbles: true,
      composed: true,
      inputType: "insertText",
      data: text,
    };
    try {
      const reason = blocked(text, line, until);
      if (reason) return reason;
      // The page can veto the approved text or perform its own edit. Keep
      // every guard active except for this exact event, including while
      // the site's handlers and their first queued updates run.
      announcing = new InputEvent("beforeinput", {
        ...input,
        cancelable: true,
      });
      if (!field.dispatchEvent(announcing)) return "veto";
      await Promise.resolve();
      const conflict = blocked(text, line, until);
      if (conflict) return conflict;
    } finally {
      cancel();
      announcing = null;
    }
    // Nothing from the file is parsed as markup. Insert at a zero-width
    // position. Never retry a write after the site's input handlers.
    const expected = reserved
      ? reserved.value.slice(0, reserved.offset) +
        text +
        reserved.value.slice(reserved.offset)
      : text;
    const node = plain ? document.createTextNode(text) : null;
    if (plain) field.replaceChildren(node);
    else if (reserved)
      field.setRangeText(text, reserved.offset, reserved.offset, "preserve");
    else field.value = text;
    field.dispatchEvent(new InputEvent("input", input));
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
        : field.value === expected) &&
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
    ...(reserved ? { line: reserved.line } : {}),
    kind: plain ? "Nur-Text-Editor" : "Mehrzeiliges Textfeld",
    expires,
  };
})();
