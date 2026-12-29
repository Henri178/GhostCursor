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
      await signal("during-table");
      await add(", Tabelle");
      helper.stdin.write("continue-table\n");
      for (const [index, part] of [" und", " die", " Präsentation"].entries()) {
        await signal("during-slides-" + index);
        await add(part);
        helper.stdin.write("continue-slides-" + index + "\n");
      }
      await signal("written");
      await add(" stehen noch aus.");
      assert.equal(await read("blurs"), 0);
      helper.stdin.end("verify\n");
      await signal("verified");
      assert.equal((await result)[0], 0);
      console.log(
        "OK Browser retained foreground, caret and eight edits without an extension",
      );
      console.log(
        "OK PowerPoint inserted and reopened three slides during three browser edits",
      );
      console.log(
        "OK Word report, Excel status and twelve typed cells reopened, occupied cell preserved",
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
  if (!office && extension !== src) {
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
      ...(office
        ? ["--disable-extensions"]
        : [
            "--disable-extensions-except=" + extension,
            "--load-extension=" + extension,
            "--enable-unsafe-extension-debugging",
          ]),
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
    if (office) {
      const page = await until(
        () => find("page", (s) => s === url),
        "local form",
      );
      assert.equal(
        await find("service_worker", (s) =>
          s.startsWith("chrome-extension://"),
        ),
        undefined,
      );
      await office(await connect(page), child.pid, url);
      assert.equal(submissions(), 0);
      return;
    }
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
    const read = fixture.evaluate;
    const tabs = (
      await send("Target.getTargets", { filter: [{ type: "tab" }] })
    ).targetInfos;
    assert.equal(tabs.length, 1);
    const tab = tabs[0];
    const uiURL = "chrome-extension://" + id + "/review.html";
    async function review(setup = "", clickSlot = false) {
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
      if (clickSlot) {
        const point = await read(
          "(()=>{const r=slot.getBoundingClientRect(),x=r.left+r.width/2,y=r.top+r.height/2;return document.elementFromPoint(x,y)===slot?{x,y}:null})()",
        );
        assert(point, "Absatz sichtbar und erreichbar");
        for (const type of ["mousePressed", "mouseReleased"])
          await fixture.call("Input.dispatchMouseEvent", {
            type,
            ...point,
            button: "left",
            clickCount: 1,
          });
        assert.equal(
          await read(
            "document.activeElement===hostField && getSelection().anchorNode===slot",
          ),
          true,
        );
      }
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
              "!!document.querySelector('#review') && document.hasFocus() && !document.hidden && (!document.querySelector('#review').hidden || !!document.body.dataset.state)",
            )
            .catch(() => false),
        "preview",
      );
      const choose = async (valid = true, mode = "") => {
        assert.equal(
          await ui.evaluate("document.getElementById('review').hidden"),
          false,
          "Vormerkung bereits vor der Dateiwahl abgelehnt",
        );
        const { root } = await ui.call("DOM.getDocument");
        const { nodeId } = await ui.call("DOM.querySelector", {
          nodeId: root.nodeId,
          selector: "#source",
        });
        await ui.call("DOM.setFileInputFiles", { nodeId, files: [source] });
        if (mode === "line")
          await until(
            () =>
              ui.evaluate(
                "document.getElementById('preview').className==='ready'",
              ),
            "draft with existing text",
          );
        else if (valid)
          await until(async () => {
            const status = await ui.evaluate(
              "[phase,document.body.dataset.reason,document.hidden,document.hasFocus(),document.querySelector('#insert').disabled]",
            );
            assert.equal(
              status[0],
              "review",
              "Vormerkung vor der Prüfung beendet " + JSON.stringify(status),
            );
            return !status[4];
          }, "draft");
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
        assert(
          [
            "insert",
            "switch",
            "tab",
            "cancel",
            "keep",
            "edit",
            "apply",
            "reset",
            "revision",
            "more",
          ].includes(button),
        );
        const point = await ui.evaluate(`(()=>{
         if(location.href!==${JSON.stringify(uiURL)} || document.hidden || !document.hasFocus())return null;
         const el=document.getElementById("${button}");
         el.scrollIntoView({block:"center"});
         const r=el.getBoundingClientRect(),x=r.left+r.width/2,y=r.top+r.height/2;
         return document.elementFromPoint(x,y)===el ? {x,y}:null;
       })()`);
        if (!point)
          throw Error(
            "Prüfelement nicht aktiv " +
              button +
              " " +
              (await ui.evaluate(`(async()=>{
          const el=document.getElementById("${button}");
          const rect=el.getBoundingClientRect();
          const win=await chrome.windows.getCurrent();
          const tab=await chrome.tabs.getCurrent();
          return JSON.stringify([phase,document.body.dataset.reason,document.hidden,document.hasFocus(),
            win.state,win.focused,tab.active,
            el.disabled,location.hash.length,rect.x,rect.y,rect.width,rect.height,
            document.elementFromPoint(rect.x+rect.width/2,rect.y+rect.height/2)?.tagName]);
        })()`)),
          );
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

    const plain = 'brief.scrollIntoView({block:"center"});brief.focus();';
    const reportSetup =
      "window.hostField=document.getElementById('report');window.slot=hostField.children[1];" +
      "slot.scrollIntoView({block:'center'});" +
      "window.heading=hostField.firstChild;window.footer=hostField.lastChild;";
    const intactReport =
      "hostField.firstChild===heading && hostField.lastChild===footer && heading.firstChild.localName==='strong' && footer.firstChild.localName==='em'";
    if (process.argv.includes("--word")) {
      if (!process.argv.includes("--visible"))
        throw Error("Use --word only with --visible");
      const usePlain = process.argv.includes("--plain");
      const report = process.argv.includes("--report");
      assert(!(report && usePlain), "Choose one target");
      const ui = await review(
        report ? reportSetup : usePlain ? plain : "",
        report,
      );
      if (report) {
        await ui.choose(false, "line");
        await ui.click("keep");
      } else await ui.choose();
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
        if (report) assert.equal(await read("slot.textContent"), "");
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
        assert.equal(
          await read("target.value"),
          usePlain || report ? "" : body,
        );
        assert.equal(await read("brief.textContent"), usePlain ? body : "");
        if (report) {
          assert.equal(await read("slot.textContent"), body);
          assert.equal(await read(intactReport), true);
        }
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
    const blockSetup =
      reportSetup + "hostField.focus();getSelection().collapse(slot,0);";
    async function paragraphChecks() {
      const literal = "Nord  +19\n<em>Nur Text</em> & Süden\n\n  Bericht";
      fs.writeFileSync(source, literal);
      const item = await review(reportSetup, true);
      assert.equal(
        await item.evaluate("document.getElementById('review').hidden"),
        false,
        "Ein ausdrücklich gewählter leerer Absatz im Teambericht muss prüfbar sein",
      );
      await item.choose(false, "line");
      assert.equal(
        await item.evaluate("document.getElementById('insert').disabled"),
        true,
      );
      assert.equal(
        await item.evaluate(
          "document.body.innerText.includes('Rückfragen am Freitag')",
        ),
        false,
      );
      assert.match(
        await item.evaluate("document.getElementById('position').textContent"),
        /Absatz 2/,
      );
      await item.click("keep");
      await item.click("insert");
      assert.equal(await item.state(), "done");
      assert.equal(await read("slot.textContent"), literal);
      assert.equal(
        await read(
          "slot.childNodes.length===1 && slot.firstChild.nodeType===3",
        ),
        true,
      );
      assert.equal(await read(intactReport), true);
      assert.deepEqual(await read("counts"), { input: 1, submit: 0, focus: 0 });
      await item.close();
      console.log(
        "OK Nur Absatz zwei ergänzt, Fett- und Kursivsatz sowie Klartext unverändert",
      );
      fs.writeFileSync(source, body);
      const rewritten = await review(
        blockSetup +
          "hostField.addEventListener('input',()=>{footer.textContent='Verändert'})",
      );
      await rewritten.choose(false, "line");
      await rewritten.click("keep");
      await rewritten.click("insert");
      assert.equal(
        await rewritten.state(),
        "inspect",
        "Seite hat den Nachbarabsatz geändert",
      );
      assert.equal(await read("footer.textContent"), "Verändert");
      assert.equal(await read("slot.textContent"), body);
      assert.deepEqual(await read("counts"), { input: 1, submit: 0, focus: 0 });
      await rewritten.close();
      console.log(
        "OK Nachträgliche Änderung im Teambericht gemeldet, kein zweiter Schreibversuch",
      );
      for (const [label, edit, expected = ""] of [
        [
          "Eigene Eingabe im Absatz",
          "slot.textContent='Eigener Stand'",
          "Eigener Stand",
        ],
        ["Austausch des Absatzes", "slot.replaceWith(slot.cloneNode(true))"],
        ["Bearbeitung im Nachbarabsatz", "footer.append('!')"],
        ["Versetzte Einfügestelle", "getSelection().collapse(footer,0)"],
        [
          "Kurz geänderte Absatzformatierung",
          "slot.className='neu';slot.removeAttribute('class')",
        ],
        [
          "Einspruch der Seite",
          "hostField.addEventListener('beforeinput',e=>e.preventDefault())",
        ],
        [
          "Eingabe beim Prüfen",
          "hostField.addEventListener('beforeinput',()=>{slot.textContent='Von der Seite'})",
          "Von der Seite",
        ],
      ]) {
        const test = await review(blockSetup);
        await test.choose(false, "line");
        await test.click("keep");
        await read(edit + ";true");
        await test.click("insert");
        assert.equal(await test.state(), "blocked", label);
        assert.equal(
          await read("hostField.children[1].textContent"),
          expected,
          label,
        );
        assert.deepEqual(await read("counts"), {
          input: 0,
          submit: 0,
          focus: 0,
        });
        await test.close();
        console.log("OK Teambericht gesperrt · " + label);
      }
      for (const [label, setup] of [
        ["Kein leerer Absatz", "slot.append('Text')"],
        ["Markierter Inhalt", "getSelection().selectAllChildren(hostField)"],
        ["Leeres Element mit Zusatzdaten", "slot.firstChild.dataset.id='old'"],
        ["Versteckter Absatz", "slot.hidden=true"],
        ["Link im Nachbarabsatz", "footer.append(document.createElement('a'))"],
        ["Fremder eingebetteter Editor", "footer.contentEditable='true'"],
        ["Eingebettetes Bild", "slot.append(document.createElement('img'))"],
        [
          "Abweichende Leerraumdarstellung",
          "document.querySelector('style').sheet.insertRule('#report p{white-space:normal!important}')",
        ],
        [
          "Maskierte Buchstaben",
          "document.querySelector('style').sheet.insertRule('#report p{-webkit-text-security:disc}')",
        ],
        [
          "Text aus dem Stylesheet",
          "document.querySelector('style').sheet.insertRule('#report p:before{content:\"Vorbelegt\"}')",
        ],
      ]) {
        const test = await review(blockSetup + setup);
        assert.equal(await test.state(), "blocked", label);
        assert.equal(await read("counts.input"), 0, label);
        await test.close();
        console.log("OK Teambericht abgewiesen · " + label);
      }
      assert.equal(submissions(), 0);
    }
    if (process.argv.includes("--paragraphs-only"))
      return await paragraphChecks();
    if (process.argv.includes("--reading-only")) return await readingChecks();
    const first = await review(
      "window.sequence=[];for(const type of ['beforeinput','input'])target.addEventListener(type,e=>sequence.push([e.type,e.inputType,e.data,e.cancelable,target.value]))",
    );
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
    assert.deepEqual(await read("sequence"), []);
    console.log("OK Script click rejected");
    await first.click("insert");
    assert.equal(await first.state(), "done");
    assert.deepEqual(await read("sequence"), [
      ["beforeinput", "insertText", body, true, ""],
      ["input", "insertText", body, false, body],
    ]);
    console.log(
      "OK Einmalige Seitenprüfung erst nach Freigabe und vor der Änderung",
    );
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
    const opening = "Prüfplan 📝\nEigene Einleitung\n";
    const closing = "\nMeine Notiz bleibt hier.";
    const draft = opening + closing;
    const reserveLine =
      "target.defaultValue=target.value=" +
      JSON.stringify(draft) +
      ";target.setSelectionRange(" +
      opening.length +
      "," +
      opening.length +
      ");";
    async function revise(panel, text) {
      await panel.click("edit");
      assert.equal(
        await panel.evaluate("document.getElementById('insert').disabled"),
        true,
      );
      await panel.click("revision");
      assert.equal(
        await panel.evaluate("document.activeElement.id"),
        "revision",
      );
      await panel.evaluate("document.getElementById('revision').select()");
      await panel.call("Input.insertText", { text });
      assert.equal(
        await panel.evaluate("document.getElementById('revision').value"),
        text,
      );
      await panel.click("apply");
      assert.equal(
        await panel.evaluate("document.getElementById('preview').textContent"),
        text,
      );
    }
    async function readingChecks() {
      const report =
        "Projekt Testpark\n" +
        "Nord, Süd und West prüfen.\n".repeat(34) +
        "Letzte Rückfrage";
      fs.writeFileSync(source, report);
      const panel = await review(reportSetup, true);
      await panel.choose(false, "line");
      const shown = () =>
        panel.evaluate("!!document.querySelector('#more:not([hidden])')");
      const range = () =>
        panel.evaluate(
          "(()=>{const p=document.getElementById('preview');return [p.scrollTop,p.clientHeight,p.scrollHeight]})()",
        );
      assert.equal(
        await shown(),
        true,
        "Verdeckte Textzeilen im Bericht müssen erkennbar sein",
      );
      for (const width of [320, 360, 960, 1280]) {
        await panel.call("Emulation.setDeviceMetricsOverride", {
          width,
          height: 640,
          deviceScaleFactor: 1,
          mobile: false,
        });
        await until(
          () => panel.evaluate("innerWidth===" + width),
          "responsive review",
        );
        const [client, scroll] = await panel.evaluate(
          "[document.documentElement.clientWidth,document.documentElement.scrollWidth]",
        );
        assert.equal(scroll, client, "Entwurf ohne seitlichen Überlauf");
        let [top, height, full] = await range();
        assert.equal(top, 0);
        assert(full > height);
        let steps = 0;
        while (top + height < full - 1) {
          const previous = top;
          await panel.click("more");
          [top, height, full] = await range();
          assert(
            top > previous && top - previous < height,
            "Weiterlesen lässt einen sichtbaren Übergang",
          );
          assert(++steps < 20);
        }
        assert.match(
          await panel.evaluate("document.getElementById('more').textContent"),
          /Anfang/,
        );
        await panel.click("more");
        assert.equal((await range())[0], 0);
        assert.equal(
          await panel.evaluate("document.getElementById('insert').disabled"),
          true,
        );
        assert.equal(
          await panel.evaluate(
            "document.getElementById('preview').textContent",
          ),
          report,
        );
        console.log(
          "OK Bis zum Ende und zurück bei " + width + " Pixeln, ohne Freigabe",
        );
      }
      await panel.click("keep");
      await panel.click("more");
      await revise(panel, "Kurzfassung.");
      assert.equal(await shown(), false);
      assert.equal(
        await panel.evaluate("document.getElementById('insert').disabled"),
        true,
      );
      await panel.click("reset");
      assert.equal(await shown(), true);
      assert.equal((await range())[0], 0);
      await panel.click("cancel");
      assert.equal(await panel.state(), "cancelled");
      assert.equal(await shown(), false);
      assert.equal(await read("counts.input"), 0);
      assert.equal(await read("slot.textContent"), "");
      assert.equal(fs.readFileSync(source, "utf8"), report);
      await panel.close();
      fs.writeFileSync(source, body);
      console.log(
        "OK Kurze Fassung, Original und Abbruch aktualisieren die Lesehilfe",
      );
    }
    async function otherTab() {
      const local = url + "?case=41031";
      const { targetId } = await send("Target.createTarget", {
        url: local,
        background: true,
      });
      const work = await connect({ targetId });
      const urlCheck = "location.href===" + JSON.stringify(local);
      await until(
        () =>
          work
            .evaluate(
              urlCheck +
                " && document.readyState==='complete' && !!document.querySelector('#notes')",
            )
            .catch(() => false),
        "working tab",
      );
      const activate = async () => {
        await send("Target.activateTarget", { targetId });
        await until(
          () =>
            work.evaluate(
              urlCheck + " && !document.hidden && document.hasFocus()",
            ),
          "working tab focused",
        );
      };
      const begin = async () => {
        const panel = await review(plain);
        await panel.choose();
        assert.equal(
          await panel.evaluate("!!document.getElementById('tab')"),
          true,
          "Ausdrückliche Wahl für das Weiterarbeiten im nächsten Tab",
        );
        await panel.click("tab");
        await panel.click("insert");
        assert.equal(await read("brief.textContent"), "");
        return panel;
      };
      const panel = await begin();
      await activate();
      await work.evaluate(
        "notes.focus();notes.setSelectionRange(notes.value.length,notes.value.length);window.blurs=0;window.addEventListener('blur',()=>blurs++);true",
      );
      let note = "Rückfrage";
      async function edit(part) {
        assert.equal(
          await work.evaluate(
            urlCheck +
              " && document.activeElement===notes && document.hasFocus() && !document.hidden && blurs===0",
          ),
          true,
        );
        await work.call("Input.insertText", { text: part });
        note += part;
        assert.deepEqual(
          await work.evaluate(
            "[notes.value,notes.selectionStart,notes.selectionEnd]",
          ),
          [note, note.length, note.length],
        );
      }
      await edit(" zur Freigabe");
      const firstEdit = await work.evaluate("Date.now()");
      assert.equal(await read("brief.textContent"), "");
      await edit(" im Januar");
      assert.equal(
        await panel.state(),
        "done",
        await panel.evaluate("document.getElementById('status').textContent"),
      );
      await edit(" bleibt offen.");
      const lastEdit = await work.evaluate("Date.now()");
      const inserted = await read("window.inserted");
      assert(
        inserted > firstEdit && inserted < lastEdit,
        "Einfügung zwischen zwei Eingaben im anderen Tab",
      );
      assert.equal(await work.evaluate("blurs"), 0);
      assert.equal(await read("brief.textContent"), body);
      assert.equal(await read("target.value"), "");
      assert.equal(await read("notes.value"), "Rückfrage");
      assert.deepEqual(await read("counts"), { input: 1, submit: 0, focus: 0 });
      log(
        "Drei Eingaben und Cursor im Arbeitstab erhalten, genau ein Text im Zieltab",
      );
      console.log("Parallel (ms)", inserted - firstEdit, lastEdit - firstEdit);
      await panel.close();

      const line = await review(reserveLine);
      await line.choose(false, "line");
      await line.click("keep");
      const revised = "Bitte die Werte für Nord bis Freitag prüfen.\n\n" + body;
      const savedSource = fs.readFileSync(source);
      await revise(line, revised);
      assert.equal(
        await line.evaluate("document.getElementById('insert').disabled"),
        true,
      );
      await line.click("keep");
      await line.click("tab");
      if (process.env.GHOST_LINE_PREVIEW) {
        const { cssContentSize } = await line.call("Page.getLayoutMetrics");
        fs.writeFileSync(
          process.env.GHOST_LINE_PREVIEW,
          Buffer.from(
            (
              await line.call("Page.captureScreenshot", {
                format: "png",
                captureBeyondViewport: true,
                clip: { ...cssContentSize, scale: 1 },
              })
            ).data,
            "base64",
          ),
        );
      }
      await line.click("insert");
      await activate();
      await work.evaluate(
        "notes.focus();notes.setSelectionRange(notes.value.length,notes.value.length);window.blurs=0;true",
      );
      await edit(" Kosten");
      const before = await work.evaluate("Date.now()");
      assert.equal(await read("target.value"), draft);
      await edit(" überprüfen");
      assert.equal(await line.state(), "done");
      await edit(".");
      const after = await work.evaluate("Date.now()");
      const filled = await read("window.inserted");
      assert(filled > before && filled < after);
      assert.equal(await work.evaluate("blurs"), 0);
      assert.equal(await read("target.value"), opening + revised + closing);
      assert.deepEqual(await read("counts"), { input: 1, submit: 0, focus: 0 });
      assert.deepEqual(fs.readFileSync(source), savedSource);
      assert.equal(
        await line.evaluate("document.getElementById('revision').value"),
        "",
      );
      assert.equal(submissions(), 0);
      log(
        "Korrektur in Leerzeile zwischen drei eigenen Eingaben, Quelldatei und Arbeitsposition unverändert",
      );
      console.log("Leerzeile (ms)", filled - before, after - before);
      await line.close();

      const team = await review(reportSetup, true);
      await team.choose(false, "line");
      await team.click("keep");
      await team.click("tab");
      await team.click("insert");
      await activate();
      await work.evaluate(
        "notes.focus();notes.setSelectionRange(notes.value.length,notes.value.length);window.blurs=0;true",
      );
      await edit(" Bericht");
      const startReport = await work.evaluate("Date.now()");
      assert.equal(await read("slot.textContent"), "");
      await edit(" für Freitag");
      assert.equal(await team.state(), "done");
      await edit(".");
      const endReport = await work.evaluate("Date.now()");
      const reported = await read("window.inserted");
      assert(reported > startReport && reported < endReport);
      assert.equal(await work.evaluate("blurs"), 0);
      assert.equal(await read("slot.textContent"), body);
      assert.equal(await read(intactReport), true);
      assert.deepEqual(await read("counts"), { input: 1, submit: 0, focus: 0 });
      assert.equal(submissions(), 0);
      log(
        "Teambericht im Hintergrund ergänzt, drei Eingaben und Schreibposition im Arbeitstab erhalten",
      );
      console.log(
        "Absatz (ms)",
        reported - startReport,
        endReport - startReport,
      );
      await team.close();

      const blocked = await begin();
      await activate();
      await read("brief.textContent='Eigener Stand';true");
      assert.equal(await blocked.state(), "blocked");
      assert.equal(await read("brief.textContent"), "Eigener Stand");
      assert.equal(await read("counts.input"), 0);
      await blocked.close();
      log("Übernahme im Zieltab während des Wechsels verwirft die Freigabe");

      const replaceFile = await begin();
      fs.writeFileSync(source, "Geänderte Testdatei nach Freigabe");
      await activate();
      assert.equal(await replaceFile.state(), "blocked");
      assert.equal(
        await replaceFile.evaluate("document.body.dataset.reason"),
        "file",
      );
      assert.equal(await read("brief.textContent"), "");
      assert.equal(await read("counts.input"), 0);
      fs.writeFileSync(source, body);
      await replaceFile.close();
      log("Datei nach Freigabe aber vor dem Tabwechsel geändert");

      const returned = await begin();
      await activate();
      const current = await find("page", (s) => s.startsWith(uiURL));
      await send("Target.activateTarget", { targetId: current.targetId });
      assert.equal(await returned.state(), "blocked");
      assert.equal(await read("brief.textContent"), "");
      await returned.close();
      log("Schnelle Rückkehr zum Prüftab widerruft die Freigabe");

      const wrong = await begin();
      await send("Target.activateTarget", { targetId: page.targetId });
      assert.equal(await wrong.state(), "blocked");
      assert.equal(await read("brief.textContent"), "");
      await wrong.close();
      log("Zurück zum Zieltab ist keine Freigabe zum Schreiben");

      const defaultMode = await review();
      await defaultMode.choose();
      await activate();
      assert.equal(await defaultMode.state(), "blocked");
      assert.equal(await read("target.value"), "");
      assert.equal(await work.evaluate("notes.value"), note);
      await defaultMode.close();
      assert.equal(submissions(), 0);
      const reload = await begin();
      await activate();
      await work.call("Page.reload");
      assert.equal(await reload.state(), "blocked");
      assert.equal(await read("counts.input"), 0);
      await reload.close();
      log("Neuladen des Arbeitstabs beendet die Freigabe");
      await send("Target.closeTarget", { targetId });
      log("Tabwechsel ohne ausdrückliche Wahl bleibt gesperrt");
    }
    if (!process.argv.includes("--guards-only")) await otherTab();
    if (process.argv.includes("--tabs-only")) return;
    const literal = "Ertrag   Süd\n<Entwurf> & <b>Übersicht</b>\n\n  Rest  ";
    fs.writeFileSync(source, literal);
    // Chromium computes pre-wrap on a plain-text editing host even if
    // the style specifies normal. Check the actual rendered whitespace.
    const textPage = await review("brief.style.whiteSpace='normal';" + plain);
    assert.equal(
      await textPage.evaluate("document.getElementById('review').hidden"),
      false,
      "Ein leerer mehrzeiliger Nur-Text-Editor muss prüfbar sein",
    );
    await textPage.choose();
    assert.deepEqual(
      await textPage.evaluate(
        "[document.getElementById('field').textContent, document.getElementById('kind').textContent]",
      ),
      ["Projektvermerk", "Nur-Text-Editor"],
    );
    assert.equal(await read("brief.textContent"), "");
    await textPage.click("insert");
    assert.equal(await textPage.state(), "done");
    assert.equal(await read("brief.textContent"), literal);
    assert.equal(await read("brief.innerText"), literal);
    assert.equal(
      await read(
        "brief.childNodes.length===1 && brief.firstChild.nodeType===3",
      ),
      true,
    );
    assert.equal(await read("target.value"), "");
    assert.equal(await read("notes.value"), "Rückfrage");
    assert.equal(await read("document.hidden && !document.hasFocus()"), true);
    assert.deepEqual(await read("counts"), { input: 1, submit: 0, focus: 0 });
    assert.equal(
      await textPage.evaluate("document.getElementById('kind').textContent"),
      "",
    );
    log("Nur-Text-Editor empfängt Leerraum und Markup als einen Textknoten");
    await textPage.close();
    fs.writeFileSync(source, body);
    const blankLine = await review(
      "brief.append(document.createElement('br'));" + plain,
    );
    await blankLine.choose();
    await blankLine.click("insert");
    assert.equal(await blankLine.state(), "done");
    assert.equal(await read("brief.textContent"), body);
    assert.equal(await read("brief.children.length"), 0);
    assert.equal(await read("counts.input"), 1);
    await blankLine.close();
    log("Leere Editorzeile im Hintergrund befüllt");
    const restore = await review();
    await restore.choose();
    await revise(restore, "Neue Zeile mit <Entwurf> & 💡");
    await restore.click("edit");
    await restore.click("reset");
    assert.equal(
      await restore.evaluate("document.getElementById('preview').textContent"),
      "Neue Zeile mit <Entwurf> & 💡",
    );
    await restore.click("reset");
    assert.equal(
      await restore.evaluate("document.getElementById('preview').textContent"),
      body,
    );
    await restore.click("insert");
    assert.equal(await restore.state(), "done");
    assert.equal(await read("target.value"), body);
    assert.deepEqual(await read("counts"), { input: 1, submit: 0, focus: 0 });
    await restore.close();
    log(
      "Änderung verwerfen und anschließend die geladene Originalfassung übernehmen",
    );
    const middle = await review(reserveLine);
    assert.equal(
      await middle.evaluate("document.getElementById('review').hidden"),
      false,
      "Leere Zeile in bestehendem Text angeboten",
    );
    assert.equal(
      await middle.evaluate("document.getElementById('field').textContent"),
      "Jahresvergleich",
    );
    assert.equal(await middle.evaluate("binding.line"), 3);
    assert.equal(
      await middle.evaluate(
        "JSON.stringify(binding).includes('Eigene Einleitung') || document.body.textContent.includes('Meine Notiz')",
      ),
      false,
    );
    await middle.choose(false, "line");
    assert.equal(
      await middle.evaluate("document.getElementById('insert').disabled"),
      true,
    );
    await middle.evaluate(
      "document.getElementById('keep').checked=true;document.getElementById('keep').dispatchEvent(new Event('change'))",
    );
    assert.equal(
      await middle.evaluate("document.getElementById('insert').disabled"),
      true,
    );
    await middle.evaluate("document.getElementById('keep').checked=false");
    await middle.click("keep");
    await middle.click("insert");
    assert.equal(await middle.state(), "done");
    assert.equal(await read("target.value"), opening + body + closing);
    assert.deepEqual(await read("counts"), { input: 1, submit: 0, focus: 0 });
    assert.equal(submissions(), 0);
    await middle.close();
    log(
      "Freigegebene Leerzeile, kein umgebender Text im Prüftab, keine Änderung an den Absätzen",
    );
    async function conflict(
      label,
      edit,
      expected = "",
      setup = "",
      expectedState = "blocked",
      addedInputs = expectedState === "inspect" ? 1 : 0,
    ) {
      const panel = await review(setup);
      if (setup.startsWith(reserveLine)) {
        await panel.choose(false, "line");
        await panel.click("keep");
      } else await panel.choose();
      await read(edit + ";true");
      const inputs = await read("counts.input");
      await panel.click("insert");
      assert.equal(await panel.state(), expectedState, label);
      assert.equal(
        await read(
          setup.includes(plain)
            ? "document.querySelector('#brief').textContent"
            : "document.querySelector('#target').value",
        ),
        expected,
        label,
      );
      assert.equal(await read("counts.submit"), 0);
      assert.equal((await read("counts.input")) - inputs, addedInputs, label);
      assert.equal(await read("notes.value"), "Rückfrage");
      log(label);
      await panel.close();
    }
    await conflict(
      "Die Seite kann die freigegebene Eingabe vor dem Schreiben ablehnen",
      "target.addEventListener('beforeinput',e=>e.preventDefault())",
    );
    await conflict(
      "Prüfung der Seite kann eine bestätigte Leerzeile ablehnen",
      "target.addEventListener('beforeinput',e=>{if(e.inputType==='insertText' && e.data===" +
        JSON.stringify(body) +
        ")e.preventDefault()})",
      draft,
      reserveLine,
    );
    await conflict(
      "Redaktionelle Sperre im Nur-Text-Editor beachtet",
      "brief.addEventListener('beforeinput',e=>e.preventDefault())",
      "",
      plain,
    );
    await conflict(
      "Eine eigene Übernahme durch die Seite wird nicht wiederholt",
      "target.addEventListener('beforeinput',e=>{e.preventDefault();target.value='Entwurf der Seite';target.dispatchEvent(new Event('input',{bubbles:true}))})",
      "Entwurf der Seite",
      "",
      "blocked",
      1,
    );
    await conflict(
      "Wechsel der Einfügestelle während der letzten Prüfung erkannt",
      "target.addEventListener('beforeinput',()=>target.setSelectionRange(0,0))",
      draft,
      reserveLine,
    );
    await conflict(
      "Ein eigener Eintrag bei der letzten Prüfung bleibt erhalten",
      "target.addEventListener('beforeinput',()=>{target.value='Online ergänzt'})",
      "Online ergänzt",
    );
    await conflict(
      "Kurzzeitige Sperre bei der letzten Prüfung widerruft auch die Leerzeile",
      "target.addEventListener('beforeinput',()=>{target.readOnly=true;target.readOnly=false})",
      draft,
      reserveLine,
    );
    await conflict(
      "Rückkehr zur freien Stelle nach fremder Eingabe gibt sie nicht erneut frei",
      "target.addEventListener('beforeinput',()=>{target.value='Übernommen';target.dispatchEvent(new Event('input',{bubbles:true}));target.value=''})",
      "",
      "",
      "blocked",
      1,
    );
    await conflict(
      "Eine direkt vorgemerkte Seitenänderung am Editor bleibt erhalten",
      "brief.addEventListener('beforeinput',()=>queueMicrotask(()=>{brief.textContent='Eigener Beitrag'}))",
      "Eigener Beitrag",
      plain,
    );
    await conflict(
      "Nachträgliche Ergänzung des bestehenden Textes geschützt",
      "target.value+=' Abends'",
      draft + " Abends",
      reserveLine,
    );
    await conflict(
      "Cursorwechsel bei gleicher Leerzeile gesperrt",
      "target.setSelectionRange(0,0)",
      draft,
      reserveLine,
    );
    await conflict(
      "Gesamtlänge mit umgebendem Text geprüft",
      "void 0",
      draft,
      reserveLine + "target.maxLength=" + (body.length + draft.length - 1),
    );
    await conflict(
      "Zwischenzeitlich geänderte Zuordnung bleibt ungültig",
      "const label=document.getElementById('brief-title').firstChild;const old=label.data;label.data='Andere Aufgabe';label.data=old",
      "",
      plain,
    );
    await conflict(
      "Vorübergehende Sperre am Formular verwirft die Prüfung",
      "target.form.setAttribute('aria-disabled','true');target.form.removeAttribute('aria-disabled')",
    );
    await conflict(
      "Eigene Textänderung in der Beschriftung sperrt alte Freigabe",
      "const label=target.parentElement.firstChild;const old=label.data;label.data='Anderer Jahresvergleich';label.data=old",
    );
    await conflict("Anderes Feld im Hintergrund ausgewählt", "notes.focus()");
    const escape = await review();
    await escape.choose();
    await escape.click("tab");
    await escape.click("insert");
    await escape.evaluate(
      "window.dispatchEvent(new KeyboardEvent('keydown',{key:'Escape'}));true",
    );
    assert.equal(await escape.evaluate("phase"), "armed");
    await escape.call("Input.dispatchKeyEvent", {
      type: "rawKeyDown",
      key: "Escape",
      code: "Escape",
      windowsVirtualKeyCode: 27,
    });
    await escape.call("Input.dispatchKeyEvent", {
      type: "keyUp",
      key: "Escape",
      code: "Escape",
      windowsVirtualKeyCode: 27,
    });
    assert.equal(
      await escape.evaluate("document.body.dataset.state"),
      "cancelled",
    );
    assert.equal(
      await escape.evaluate(
        "document.getElementById('source').value+document.getElementById('preview').textContent+document.getElementById('field').textContent+document.getElementById('site').textContent",
      ),
      "",
    );
    assert.equal(await read("counts.input"), 0);
    log(
      "Escape widerruft den bestätigten Tabwechsel und entfernt die Vorschau",
    );
    await escape.close();
    if (process.argv.includes("--guards-only")) return;
    await paragraphChecks();
    await readingChecks();
    await conflict(
      "Eigener Vermerk bleibt erhalten",
      "brief.textContent='Meine Eingabe'",
      "Meine Eingabe",
      plain,
    );
    await conflict(
      "Zwischenzeitlicher Editorwechsel erkannt",
      "brief.textContent='x';brief.replaceChildren()",
      "",
      plain,
    );
    await conflict(
      "Verändertes Zeilenende abgelehnt",
      "brief.firstChild.id='geändert';brief.firstChild.removeAttribute('id')",
      "",
      "brief.append(document.createElement('br'));" + plain,
    );
    await conflict(
      "Neu benannter Editor gesperrt",
      "document.getElementById('brief-title').textContent='Anderes Projekt'",
      "",
      plain,
    );
    await conflict(
      "Austausch der Beschriftung abgelehnt",
      "const title=document.getElementById('brief-title');title.replaceWith(title.cloneNode(true))",
      "",
      plain,
    );
    await conflict(
      "Übernahme durch anderen Editor erkannt",
      "brief.replaceWith(brief.cloneNode(true))",
      "",
      plain,
    );
    await conflict(
      "Moduswechsel und Rückkehr entwerten die Freigabe",
      "brief.contentEditable='true';brief.contentEditable='plaintext-only'",
      "",
      plain,
    );
    await conflict(
      "Änderung durch die Seite bleibt erhalten",
      "brief.addEventListener('input',()=>{brief.textContent='geprüft'})",
      "geprüft",
      plain,
      "inspect",
    );
    await conflict(
      "Neue Auszeichnung durch die Seite wird gemeldet",
      "brief.addEventListener('input',()=>{const span=document.createElement('span');span.textContent=brief.textContent;brief.replaceChildren(span)})",
      body,
      plain,
      "inspect",
    );
    await conflict(
      "eigenen Text erhalten",
      "target.value='Selbst geschrieben'",
      "Selbst geschrieben",
    );
    await conflict(
      "Tippen und Entfernen widerruft Vormerkung",
      "target.value='x';target.dispatchEvent(new Event('input',{bubbles:true}));target.value=''",
    );
    await conflict(
      "Ersatzfeld mit derselben ID abgelehnt",
      "target.replaceWith(target.cloneNode(true))",
    );
    await conflict(
      "Formularziel geändert",
      "target.form.action='/anderes-ziel'",
    );
    const navigation = await review();
    await navigation.choose();
    await read("location.hash='neue-auswahl'; true");
    assert.equal(await navigation.state(), "blocked");
    assert.equal(
      await navigation.evaluate(
        "document.getElementById('review').hidden && document.getElementById('preview').textContent===''",
      ),
      true,
    );
    assert.equal(await read("counts.input"), 0);
    assert.equal(await read("target.value"), "");
    await navigation.close();
    log("Geänderte Adresse schließt den Prüfschritt bereits vor dem Klick");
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
      ["Rich-Text-Editor", "brief.contentEditable='true';" + plain],
      [
        "Einzeiliger Editor",
        "brief.removeAttribute('aria-multiline');" + plain,
      ],
      ["Unbestimmte Editorrolle", "brief.removeAttribute('role');" + plain],
      [
        "Verschachtelter Editor",
        "brief.parentElement.contentEditable='true';brief.tabIndex=0;" + plain,
      ],
      [
        "Texteingabe in editierbarem Formular",
        "target.parentElement.contentEditable='true'",
      ],
      [
        "Bearbeitete Leerzeile",
        "brief.innerHTML='<br data-owner=team>' ;" + plain,
      ],
      [
        "Bestehende Struktur",
        "brief.append(document.createElement('span'));" + plain,
      ],
      ["Unsichtbarer Text", "brief.textContent='\u200b';" + plain],
      [
        "Mehrdeutige Beschriftung",
        "document.body.append(document.getElementById('brief-title').cloneNode(true));" +
          plain,
      ],
      [
        "Unvollständige Beschriftung",
        "brief.setAttribute('aria-labelledby','brief-title unknown');" + plain,
      ],
      [
        "Vertraulicher Editor",
        "document.getElementById('brief-title').textContent='Private Key';" +
          plain,
      ],
      [
        "Editor im Passwortformular",
        "brief.parentElement.insertAdjacentHTML('beforeend','<input type=password>');" +
          plain,
      ],
      [
        "Editor mit fremdem Ziel",
        "brief.closest('form').action='https://example.invalid/';" + plain,
      ],
      [
        "Editor in gesperrtem Bereich",
        "brief.parentElement.setAttribute('aria-disabled','TRUE');" + plain,
      ],
      [
        "Editor mit gesperrtem Markup",
        "brief.setAttribute('aria-readonly','TRUE');" + plain,
      ],
      [
        "Abweichende Leeranzeige",
        "brief.style.webkitTextSecurity='disc';" + plain,
      ],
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
      ["Markierter Absatz", reserveLine + "target.select()"],
      [
        "Ziel mit Leerzeichen statt leerer Zeile",
        "target.value='A\\n \\nB';target.setSelectionRange(2,2)",
      ],
      [
        "Leere erste Zeile vor bestehendem Inhalt",
        "target.value='\\nSchon da';target.setSelectionRange(0,0)",
      ],
      [
        "Sehr langer bestehender Text",
        "target.value='A\\n\\n'+'X'.repeat(16000);target.setSelectionRange(2,2)",
      ],
    ]) {
      const result = await review(setup);
      assert.equal(
        await result.evaluate("document.body.dataset.state"),
        "blocked",
        label,
      );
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
