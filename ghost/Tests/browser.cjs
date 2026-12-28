// Real Chromium, disposable profile, local page and the unmodified manifest.
// Use a private pipe to this child only, with native tab visibility and focus.
const assert = require("node:assert/strict");
const fs = require("node:fs");
const path = require("node:path");
const { example } = require("./browser-demo.cjs");
const os = require("node:os");
const { spawn, execFileSync } = require("node:child_process");
const { once } = require("node:events");
const { setTimeout: wait } = require("node:timers/promises");

async function until(probe, message) {
  const expires = Date.now() + 25000;
  while (Date.now() < expires) {
    const value = await probe();
    if (value) return value;
    await wait(100);
  }
  throw Error("Timeout: " + message);
}

async function officeTest(folder) {
  if (
    !folder ||
    fs.existsSync(folder) ||
    !process.argv.includes("--visible") ||
    process.argv.includes("--word")
  )
    throw Error("Use --visible --office with a new local directory");
  const helper = spawn(
    path.join(
      __dirname,
      "bin",
      "Release",
      "net10.0-windows",
      "GhostChecks.exe",
    ),
    ["--office-browser", path.resolve(folder)],
    { windowsHide: true, stdio: ["pipe", "pipe", "inherit"] },
  );
  const result = once(helper, "exit");
  let output = "";
  helper.stdout.setEncoding("utf8").on("data", (s) => (output += s));
  const signal = async (name) => {
    await until(() => output.includes(name) || helper.exitCode !== null, name);
    const fault = output
      .split(/\r?\n/)
      .find((s) => s.startsWith("System."))
      ?.slice(0, 120);
    assert(
      output.includes(name),
      "Missing Office stage " + name + (fault ? " · " + fault : ""),
    );
  };
  try {
    await signal("ready");
    await run(async (fixture, pid, url) => {
      const read = fixture.evaluate;
      const loaded = await fixture.call("Page.navigate", {
        url: url + "?case=0",
      });
      if (loaded.errorText) throw Error(loaded.errorText);
      url += "?case=0";
      await wait(250);
      await until(
        () =>
          read(
            "document.readyState==='complete' && document.hasFocus() && !!document.querySelector('#notes')",
          ).catch(() => false),
        "own foreground test form",
      );
      await read(
        "notes.focus();notes.setSelectionRange(notes.value.length,notes.value.length);window.blurs=0;window.addEventListener('blur',()=>blurs++);true",
      );
      let expected = "Rückfrage";
      const add = async (text) => {
        assert(
          await read(
            "location.href===" +
              JSON.stringify(url) +
              " && !document.hidden && document.hasFocus() && document.activeElement===notes && blurs===0",
          ),
        );
        await fixture.call("Input.insertText", { text });
        expected += text;
        assert.equal(await read("notes.value"), expected);
        assert.equal(await read("notes.selectionStart"), expected.length);
        assert.equal(await read("target.value"), "");
      };
      await add(" zum Testpark");
      helper.stdin.write(pid + "\n");
      await signal("during-word");
      await add(" · Termin");
      helper.stdin.write("continue-word\n");
      await signal("during-excel");
      await add(" für Januar");
      helper.stdin.write("continue-excel\n");
      await signal("written");
      await add(" steht noch aus.");
      assert.equal(await read("blurs"), 0);
      helper.stdin.end("verify\n");
      await signal("verified");
      assert.equal((await result)[0], 0);
      console.log("OK Browser retained foreground, caret and four edits");
      console.log(
        "OK Word report and Excel status saved and reopened, occupied cell preserved",
      );
    });
  } finally {
    if (!helper.stdin.writableEnded) helper.stdin.end();
    await result;
  }
}

async function run(office) {
  const src = path.resolve(__dirname, "../browser");
  const extension = process.env.GHOST_BROWSER_DIR
    ? path.resolve(process.env.GHOST_BROWSER_DIR)
    : src;
  if (extension !== src) {
    const names = [
      "manifest.json",
      "field.js",
      "worker.js",
      "review.js",
      "review.css",
      "review.html",
      "README.md",
    ];
    assert.deepEqual(
      fs.readdirSync(extension).sort(),
      [...names, "LICENSE.txt"].sort(),
    );
    for (const name of names) {
      const file = path.join(extension, name);
      assert(fs.lstatSync(file).isFile());
      assert.equal(
        fs.readFileSync(file, "utf8"),
        fs.readFileSync(path.join(src, name), "utf8").replaceAll("\r\n", "\n"),
        name,
      );
    }
  }
  const chrome = process.env.GHOST_CHROMIUM;
  if (!chrome || !fs.existsSync(chrome))
    throw Error("Set GHOST_CHROMIUM to a Chrome for Testing executable.");
  const directory = fs.mkdtempSync(
    path.join(os.tmpdir(), "ghostcursor-editor-browser-"),
  );
  const source = path.join(directory, "GhostCursor - Bericht.txt");
  let body = "Nord +14 MWh, Süd −4 MWh";
  const { server, url, submissions } = await example();
  const profile = path.join(directory, "profile");
  const child = spawn(
    chrome,
    [
      "--user-data-dir=" + profile,
      "--no-first-run",
      "--no-default-browser-check",
      "--disable-sync",
      "--disable-background-networking",
      "--disable-extensions-except=" + extension,
      "--load-extension=" + extension,
      "--enable-unsafe-extension-debugging",
      "--remote-debugging-pipe",
      ...(process.argv.includes("--visible") ? [] : ["--headless=new"]),
      "--window-size=1140,850",
      url,
    ],
    {
      // On Windows a hidden launch can leave a Chromium tab focused in
      // DevTools even when its native window is still invisible.
      windowsHide: !process.argv.includes("--visible"),
      stdio: ["ignore", "ignore", "ignore", "pipe", "pipe"],
    },
  );
  const closed = once(child, "exit");
  const pending = new Map();
  let counter = 0,
    tail = "";
  child.stdio[4].setEncoding("utf8").on("data", (chunk) => {
    const frames = (tail + chunk).split("\0");
    tail = frames.pop();
    for (const frame of frames) {
      const result = JSON.parse(frame);
      pending.get(result.id)?.(result);
    }
  });
  function send(method, params = {}, sessionId) {
    return new Promise((resolve, reject) => {
      const id = ++counter;
      const timeout = setTimeout(() => {
        pending.delete(id);
        reject(Error(method + " timed out"));
      }, 15000);
      pending.set(id, (result) => {
        clearTimeout(timeout);
        pending.delete(id);
        if (result.error) reject(Error(method + " " + result.error.message));
        else resolve(result.result);
      });
      child.stdio[3].write(
        JSON.stringify({ id, method, params, sessionId }) + "\0",
      );
    });
  }
  async function find(type, match) {
    const { targetInfos } = await send("Target.getTargets", {
      filter: [{ type }],
    });
    return targetInfos.find((t) => match(t.url));
  }
  async function connect(target) {
    const { sessionId } = await send("Target.attachToTarget", {
      targetId: target.targetId,
      flatten: true,
    });
    const call = (method, params) => send(method, params, sessionId);
    async function evaluate(expression) {
      const { result, exceptionDetails } = await call("Runtime.evaluate", {
        expression,
        returnByValue: true,
        awaitPromise: true,
      });
      if (exceptionDetails)
        throw Error(
          exceptionDetails.exception?.description || exceptionDetails.text,
        );
      return result.value;
    }
    return { call, evaluate };
  }
  try {
    execFileSync(
      path.join(
        __dirname,
        "bin",
        "Release",
        "net10.0-windows",
        "GhostChecks.exe",
      ),
      ["--editor-sample", directory],
      { windowsHide: true, timeout: 15000 },
    );
    assert.equal(fs.readFileSync(source, "utf8"), body);
    if (process.env.GHOST_OFFICE_SAMPLE) {
      const current = fs.readFileSync(process.env.GHOST_OFFICE_SAMPLE, "utf8");
      assert(
        current.startsWith("Auswertung · Testpark") &&
          current.includes("Nord   +19,0 MWh") &&
          !current.includes("+14,0"),
      );
      fs.writeFileSync(source, current);
      body = current.replace(/\r\n?/g, "\n");
    }
    const worker = await until(
      () => find("service_worker", (s) => s.endsWith("/worker.js")),
      "extension",
    );
    const id = new URL(worker.url).hostname;
    const page = await until(
      () => find("page", (s) => s === url),
      "local form",
    );
    const fixture = await connect(page);
    if (office) {
      await office(fixture, child.pid, url);
      assert.equal(submissions(), 0);
      return;
    }
    const read = fixture.evaluate;
    const tabs = (
      await send("Target.getTargets", { filter: [{ type: "tab" }] })
    ).targetInfos;
    assert.equal(tabs.length, 1);
    const tab = tabs[0];
    const uiURL = "chrome-extension://" + id + "/review.html";
    async function review(setup = "") {
      await send("Target.activateTarget", { targetId: page.targetId });
      const loaded = await fixture.call("Page.navigate", {
        url: url + "?case=" + counter,
      });
      if (loaded.errorText) throw Error(loaded.errorText);
      await wait(200);
      await until(
        () =>
          read(
            "location.origin+location.pathname===" +
              JSON.stringify(url) +
              " && !!document.getElementById('target') && document.readyState==='complete' && document.hasFocus()",
          ).catch(() => false),
        "focus on the test form",
      );
      await read(
        "window.counts={input:0,submit:0,focus:0}; for(const event of ['input','submit'])document.addEventListener(event,e=>{counts[event]++;if(event==='input')window.inserted=Date.now();e.preventDefault()});window.addEventListener('focus',()=>counts.focus++);document.getElementById('target').focus();" +
          setup +
          ";true",
      );
      await send("Extensions.triggerAction", { id, targetId: tab.targetId });
      const reviewPage = await until(
        () => find("page", (s) => s.startsWith(uiURL)),
        "review tab",
      );
      const ui = await connect(reviewPage);
      await until(
        () =>
          ui
            .evaluate(
              "!!document.querySelector('#review') && (!document.querySelector('#review').hidden || !!document.body.dataset.state)",
            )
            .catch(() => false),
        "preview",
      );
      const choose = async (valid = true) => {
        const { root } = await ui.call("DOM.getDocument");
        const { nodeId } = await ui.call("DOM.querySelector", {
          nodeId: root.nodeId,
          selector: "#source",
        });
        await ui.call("DOM.setFileInputFiles", { nodeId, files: [source] });
        if (valid)
          await until(
            () => ui.evaluate("!document.querySelector('#insert').disabled"),
            "draft",
          );
        else
          await until(
            () =>
              ui.evaluate(
                "document.getElementById('status').textContent.includes('UTF-8')",
              ),
            "file rejected",
          );
      };
      const click = async (button) => {
        assert(["insert", "switch", "cancel"].includes(button));
        const point = await ui.evaluate(`(()=>{
         if(location.href!==${JSON.stringify(uiURL)} || document.hidden || !document.hasFocus())return null;
         const el=document.getElementById("${button}");
         el.scrollIntoView({block:"center"});
         const r=el.getBoundingClientRect(),x=r.left+r.width/2,y=r.top+r.height/2;
         return document.elementFromPoint(x,y)===el ? {x,y}:null;
       })()`);
        assert(point, "Own visible review control required");
        for (const type of ["mousePressed", "mouseReleased"])
          await ui.call("Input.dispatchMouseEvent", {
            type,
            ...point,
            button: "left",
            clickCount: 1,
          });
      };
      const state = () =>
        until(() => ui.evaluate("document.body.dataset.state"), "result");
      const close = async () => {
        await send("Target.closeTarget", { targetId: reviewPage.targetId });
        await until(
          async () => !(await find("page", (s) => s.startsWith(uiURL))),
          "review closed",
        );
      };
      return { ...ui, click, choose, state, close };
    }

    if (process.argv.includes("--word")) {
      if (!process.argv.includes("--visible"))
        throw Error("Use --word only with --visible");
      const ui = await review();
      await ui.choose();
      const word = spawn(
        path.join(
          __dirname,
          "bin",
          "Release",
          "net10.0-windows",
          "GhostChecks.exe",
        ),
        ["--browser-word", String(child.pid)],
        { windowsHide: true, stdio: ["pipe", "pipe", "inherit"] },
      );
      const result = once(word, "exit");
      let output = "";
      word.stdout.setEncoding("utf8").on("data", (s) => (output += s));
      try {
        await until(
          () => output.includes("ready") || word.exitCode !== null,
          "test Word document",
        );
        assert(output.includes("ready"), "A fresh test document is required");
        if (process.env.GHOST_TIMING)
          await ui.evaluate(`(()=>{
         const now=Date.now();
         window.timeline=[];
         const mark=(kind)=>timeline.push([Date.now()-now,kind,document.hasFocus(),document.hidden,phase]);
         window.addEventListener("focus",()=>mark("focus"));
         window.addEventListener("blur",()=>mark("blur"));
         chrome.windows.onFocusChanged.addListener(id=>mark("windows "+id));
         const probe=setInterval(async()=>{
            if(timeline.length>60)clearInterval(probe);
            mark("focused "+(await chrome.windows.getCurrent()).focused);
         },250);
         mark("start");
       })()`);
        await ui.click("switch");
        await ui.click("insert");
        assert.equal(await read("target.value"), "");
        word.stdin.end("start\n");
        const [code] = await result;
        assert.equal(code, 0, output);
        const [, start, end] = output.match(/verified (\d+) (\d+)/) || [];
        const inserted = await read("window.inserted");
        const completion = await ui.state();
        if (process.env.GHOST_TIMING)
          console.log(
            JSON.stringify(await ui.evaluate("timeline")),
            Number(end) - Number(start),
          );
        assert.equal(
          completion,
          "done",
          await ui.evaluate("document.body.dataset.reason"),
        );
        assert(
          inserted > Number(start) && inserted < Number(end),
          "Insertion must occur between two actual Word edits",
        );
        assert.equal(await read("target.value"), body);
        assert.equal(await read("notes.value"), "Rückfrage");
        assert.deepEqual(await read("counts"), {
          input: 1,
          submit: 0,
          focus: 0,
        });
        assert.equal(submissions(), 0);
        console.log(
          "OK Browser insertion overlapped Word editing, foreground retained",
        );
        console.log(
          "Timing (ms)",
          inserted - Number(start),
          Number(end) - Number(start),
        );
      } finally {
        if (!word.stdin.writableEnded) word.stdin.end();
        await result;
      }
      await ui.close();
      return;
    }
    const first = await review();
    assert.equal(
      await first.evaluate("document.getElementById('review').hidden"),
      false,
    );
    await first.choose();
    assert.equal(
      await first.evaluate("document.getElementById('preview').textContent"),
      body,
    );
    assert.equal(await read("target.value"), "");
    if (process.env.GHOST_PREVIEW)
      fs.writeFileSync(
        process.env.GHOST_PREVIEW,
        Buffer.from(
          (await first.call("Page.captureScreenshot", { format: "png" })).data,
          "base64",
        ),
      );
    console.log(
      "Background",
      await read("[document.visibilityState,document.hasFocus()]"),
    );
    await first.evaluate("document.getElementById('insert').click()");
    await wait(250);
    assert.equal(
      await read("target.value"),
      "",
      "Script clicks cannot approve",
    );
    assert.equal(
      await first.evaluate("document.querySelector('#insert').disabled"),
      false,
    );
    console.log("OK Script click rejected");
    await first.click("insert");
    assert.equal(await first.state(), "done");
    assert.equal(await read("target.value"), body);
    assert.equal(await read("notes.value"), "Rückfrage");
    assert.equal(await read("document.hidden&&!document.hasFocus()"), true);
    assert.deepEqual(await read("counts"), { input: 1, submit: 0, focus: 0 });
    assert.equal(submissions(), 0);
    console.log(
      "OK Windows export, real action, single background write, notes, focus, no submit",
    );
    await first.close();

    const log = (message) => console.log("OK " + message);
    async function conflict(
      label,
      edit,
      expected = "",
      setup = "",
      expectedState = "blocked",
    ) {
      const panel = await review(setup);
      await panel.choose();
      await read(edit + ";true");
      await panel.click("insert");
      assert.equal(await panel.state(), expectedState, label);
      assert.equal(
        await read("document.querySelector('#target').value"),
        expected,
        label,
      );
      assert.equal(await read("counts.submit"), 0);
      assert.equal(await read("notes.value"), "Rückfrage");
      log(label);
      await panel.close();
    }
    await conflict(
      "eigenen Text erhalten",
      "target.value='Selbst geschrieben'",
      "Selbst geschrieben",
    );
    await conflict(
      "Tippen und Entfernen widerruft Vormerkung",
      "target.value='x';target.dispatchEvent(new Event('input'));target.value=''",
    );
    await conflict(
      "Ersatzfeld mit derselben ID abgelehnt",
      "target.replaceWith(target.cloneNode(true))",
    );
    await conflict(
      "Formularziel geändert",
      "target.form.action='/anderes-ziel'",
    );
    await conflict(
      "geänderte Adresse abgelehnt",
      "location.hash='neue-auswahl'",
    );
    await conflict(
      "verdecktes Ziel abgelehnt",
      "target.parentNode.style.display='none'",
    );
    await conflict(
      "zu kurzer Platz im Formular",
      "void 0",
      "",
      "target.maxLength=3",
    );
    await conflict(
      "Reaktion der Webseite erkannt, keine Wiederholung",
      "target.addEventListener('input',()=>{target.value='Vom Formular ersetzt'})",
      "Vom Formular ersetzt",
      "",
      "inspect",
    );
    await conflict(
      "Versetztes Rücksetzen im Formular erkannt",
      "target.addEventListener('input',()=>queueMicrotask(()=>{target.value=''}))",
      "",
      "",
      "inspect",
    );
    await conflict(
      "Neues Ziel mit gleichem Feldnamen abgelehnt",
      "target.parentElement.firstChild.data='Andere Aufgabe'",
    );
    await conflict(
      "Vorgemerktes Feld ausgebaut und wieder eingesetzt",
      "const p=target.parentNode,old=target;old.remove();p.append(old)",
    );
    await conflict(
      "Änderung der Schreibsperre widerruft Vormerkung",
      "target.readOnly=true;target.readOnly=false",
    );
    for (const [label, setup] of [
      ["schreibgeschütztes Feld", "target.readOnly=true"],
      [
        "Formular mit Passwort",
        "target.form.insertAdjacentHTML('beforeend','<input type=password>')",
      ],
      [
        "Passwort neben dem zugehörigen Formular",
        "target.form.id='demo';document.body.insertAdjacentHTML('beforeend','<input form=demo type=password>')",
      ],
      [
        "Einmalcode",
        "target.setAttribute('autocomplete','section-check one-time-code')",
      ],
      ["Geheimnis im Feldnamen", "target.name='api_key'"],
      [
        "Formular mit fremdem Ziel",
        "target.form.setAttribute('action','https://example.invalid/submit')",
      ],
      ["Feld ohne Beschriftung", "target.parentElement.firstChild.remove()"],
      ["Feld mit anderer Rolle", "target.setAttribute('role','combobox')"],
      ["Vollständig überdeckte Eingabe", "target.style.opacity='0'"],
      ["bereits ausgefülltes Feld", "target.value='Privat'"],
    ]) {
      const result = await review(setup);
      assert.equal(await result.state(), "blocked");
      assert.equal(await read("counts.input"), 0);
      log(label + " gesperrt");
      await result.close();
    }
    const files = await review();
    for (const [i, invalid] of [
      " ".repeat(20),
      "x".repeat(4001),
      "A\u202EB",
      Buffer.from([0xc3, 0x28]),
      "\u0000",
    ].entries()) {
      fs.writeFileSync(source, invalid);
      await files.choose(false);
      assert.equal(
        await files.evaluate("document.querySelector('#insert').disabled"),
        true,
      );
      assert.equal(await read("counts.input"), 0);
      assert.equal(
        await files.evaluate("document.querySelector('#source').files.length"),
        0,
      );
      await files.evaluate(
        "document.querySelector('#status').textContent='';true",
      );
      log("Ungültige Datei gesperrt " + (i + 1));
    }
    fs.writeFileSync(source, body);
    await files.choose();
    await files.click("cancel");
    assert.equal(await files.state(), "cancelled");
    assert.equal(
      await files.evaluate("document.querySelector('#preview').textContent"),
      "",
    );
    await files.close();
    const cancel = await review();
    await cancel.choose();
    await cancel.click("switch");
    await cancel.click("insert");
    assert.equal(await read("target.value"), "");
    await cancel.click("cancel");
    assert.equal(await cancel.state(), "cancelled");
    assert.equal(await read("target.value"), "");
    log("Freigabe für Fensterwechsel abgebrochen");
    await cancel.close();

    const replaced = await review();
    await replaced.choose();
    fs.writeFileSync(source, "Neue Version ohne Freigabe");
    await replaced.click("insert");
    assert.equal(await replaced.state(), "blocked");
    assert.equal(await read("target.value"), "");
    fs.writeFileSync(source, body);
    log("Datei nach Durchsicht geändert");
    await replaced.close();
    const expired = await review();
    await expired.choose();
    await expired.evaluate("Date.now = () => Number.MAX_SAFE_INTEGER; true");
    assert.equal(await expired.state(), "blocked");
    assert.equal(await read("target.value"), "");
    log("abgelaufene Freigabe gesperrt");
    await expired.close();
    const returned = await review();
    await returned.choose();
    await send("Target.activateTarget", { targetId: page.targetId });
    assert.equal(await returned.state(), "blocked");
    assert.equal(await read("target.value"), "");
    log("Rückkehr zur Seite entwertet die Vorschau");
    await returned.close();
    assert.equal(submissions(), 0);
  } finally {
    server.close();
    if (child.exitCode === null) await send("Browser.close").catch(() => {});
    await closed;
    // Own unique temp directory. Never use a supplied profile.
    if (
      path.dirname(directory) === path.resolve(os.tmpdir()) &&
      path.basename(directory).startsWith("ghostcursor-editor-browser-") &&
      !fs.lstatSync(directory).isSymbolicLink()
    )
      fs.rmSync(directory, { recursive: true, maxRetries: 5, retryDelay: 200 });
  }
}
const officeAt = process.argv.indexOf("--office");
(officeAt === -1 ? run() : officeTest(process.argv[officeAt + 1])).catch(
  (error) => {
    console.error(error);
    process.exitCode = 1;
  },
);
