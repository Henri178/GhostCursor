// An isolated Electron fixture and the real WPF window. No clipboard write,
// mail access, microphone, capture or simulated keystrokes. The optional
// --live-chatgpt switch sends only the fixed example via the existing account.
const { app, BrowserWindow } = require("electron");
const { spawn, execFile } = require("node:child_process");
const { promisify } = require("node:util");
const { once } = require("node:events");
const { setTimeout: wait } = require("node:timers/promises");
const { ghostHost } = require("../app/ghost");
const path = require("node:path");
const assert = require("node:assert/strict");
const fs = require("node:fs");
const os = require("node:os");
app.setPath("userData", fs.mkdtempSync(path.join(os.tmpdir(), "ghost-test-")));
async function check() {
  await app.whenReady();
  const live = process.argv.includes("--live-chatgpt");
  app.setAccessibilitySupportEnabled(true);
  const surface = new BrowserWindow({
    width: 480,
    height: 240,
    webPreferences: { sandbox: true },
  });
  await surface.loadURL(
    "data:text/html,<title>GhostCursor Test</title><h2>Opensky test window</h2>",
  );
  if (process.argv.includes("--selection")) {
    surface.focus();
    if (!surface.isFocused()) {
      // Windows can defer foreground activation. Wait for the isolated
      // fixture to be activated rather than reading another application.
      await Promise.race([
        once(surface, "focus"),
        wait(60000).then(() => {
          throw Error("Test window remained inactive");
        }),
      ]);
    }
    await surface.webContents.executeJavaScript(
      `{
        // A deeply nested accessible editor, like the one in VS Code.
        let parent = document.body;
        for (let i = 0; i < 32; i++) {
          const group = document.createElement('div');
          group.setAttribute('role', 'group');
          group.setAttribute('aria-label', 'Editor group ' + i);
          parent.append(group);
          parent = group;
        }
        const field = document.createElement('textarea');
        field.value = 'Before GhostCursor Browser Test After';
        parent.append(field);
        field.focus();
        field.setSelectionRange(7, 31);
      }`,
    );
    await wait(800);
    const result = await promisify(execFile)(
      path.resolve("ghost/Tests/bin/Release/net10.0-windows/GhostChecks.exe"),
      [
        "--selection",
        String(surface.getNativeWindowHandle().readInt32LE()),
        String(process.pid),
      ],
      { windowsHide: true, timeout: 18000 },
    );
    console.log(result.stdout.trim());
    await surface.webContents.executeJavaScript(
      "document.querySelector('textarea').value='';document.querySelector('textarea').focus()",
    );
    await wait(600);
    const field = await promisify(execFile)(
      path.resolve("ghost/Tests/bin/Release/net10.0-windows/GhostChecks.exe"),
      [
        "--field",
        String(surface.getNativeWindowHandle().readInt32LE()),
        String(process.pid),
      ],
      { windowsHide: true, timeout: 18000 },
    );
    console.log(field.stdout.trim());
    assert.equal(
      await surface.webContents.executeJavaScript(
        "document.querySelector('textarea').value",
      ),
      "GhostCursor Testfeld",
    );
    await surface.webContents.executeJavaScript(`
      {
        const list = document.createElement('select');
        list.multiple = true;
        for (const name of ['Bildauswahl','Ignorieren','Farbstudie']) {
          const option = new Option(name, name);
          list.add(option);
          option.selected = name !== 'Ignorieren';
        }
        document.body.replaceChildren(list);
        list.focus();
      }
    `);
    await wait(600);
    const items = await promisify(execFile)(
      path.resolve("ghost/Tests/bin/Release/net10.0-windows/GhostChecks.exe"),
      [
        "--items",
        String(surface.getNativeWindowHandle().readInt32LE()),
        String(process.pid),
      ],
      { windowsHide: true, timeout: 18000 },
    );
    console.log(items.stdout.trim());
    await surface.webContents.executeJavaScript(
      "document.body.replaceChildren()",
    );
  }
  let child;
  const text =
    "Zur Auswahl stehen 23 Vorschläge. Bitte prüfe die drei Entwürfe.";
  let calls = 0;
  let releaseParallel;
  const pages = [];
  const host = ghostHost(
    path.resolve(
      process.argv[2] && !process.argv[2].startsWith("--")
        ? process.argv[2]
        : "ghost/bin/Release/net10.0-windows/publish",
    ),
    () => {},
    (file, args, opts) =>
      (child = spawn(file, args, {
        ...opts,
        env: {
          ...opts.env,
          APPDATA: app.getPath("userData"),
          LOCALAPPDATA: app.getPath("userData"),
        },
      })),
    undefined,
    {
      describe: () => ({ provider: "chatgpt" }),
      navigate: (page) => pages.push(page),
      accountKey: () => "a".repeat(64),
      profile: async (scan) => ({
        key: "a".repeat(64),
        ...(scan
          ? { areas: ["Slides", "Table"], look: 1, points: 3, formal: true }
          : {}),
      }),
      connect: () => ({ provider: "chatgpt" }),
      generate: async (account, q, signal) => {
        assert.equal(q.text, text);
        assert.deepEqual(q.style, { look: "Native", points: 5, formal: false });
        calls++;
        if (live)
          return require("../app/ghost-model").generate(account, q, signal);
        if (calls === 2) {
          await new Promise((resolve) => {
            releaseParallel = resolve;
          });
          assert(!signal.aborted);
          return {
            text: "Getrennter Vorschlag aus dem Hintergrund.",
            model: "FixtureModel",
          };
        }
        return { text: "Integrationstest erfolgreich", model: "FixtureModel" };
      },
    },
  );
  host.open();
  const exited = once(child, "exit");
  async function ui(name, click = false) {
    const revision = click === "revise" || click === "checkRevision";
    const sample = revision
      ? "Gekürzte Mail für das Testteam"
      : "Eigener Text bleibt lokal";
    const command = [
      "$ErrorActionPreference='Stop'",
      "Add-Type -AssemblyName UIAutomationClient",
      "$p=Get-Process -Id " + child.pid,
      "$until=[DateTime]::UtcNow.AddSeconds(" + (live ? 50 : 15) + ")",
      "$match=New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::NameProperty,'" +
        name +
        "')",
      "while([DateTime]::UtcNow -lt $until){$p.Refresh(); if($p.HasExited){break}; if($p.MainWindowHandle -ne 0){",
      "$root=[System.Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)",
      "$el=$root.FindFirst([System.Windows.Automation.TreeScope]::Descendants,$match)",
      "if($el){" +
        (click === "expand"
          ? "$el.GetCurrentPattern([System.Windows.Automation.ExpandCollapsePattern]::Pattern).Expand();"
          : click === "note" || click === "revise"
            ? `$el.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).SetValue('${sample}');`
            : click === "checkNote" || click === "checkRevision"
              ? `if($el.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).Current.Value -ne '${sample}'){throw 'Changed local text'};`
              : click === "toggle"
                ? "$el.GetCurrentPattern([System.Windows.Automation.TogglePattern]::Pattern).Toggle();"
                : click
                  ? "$el.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke();"
                  : "") +
        "exit 0}}; Start-Sleep -Milliseconds 180}; $root.FindAll([System.Windows.Automation.TreeScope]::Descendants,[System.Windows.Automation.Condition]::TrueCondition) | ForEach-Object {$_.Current.Name} | Where-Object {$_ -match '^(GhostCursor|Bereit|Opensky|Entwurf|Auswahl|Notiz|ChatGPT|KI nicht|Original|Mit ChatGPT|Vorschläge|Aus Opensky|Verwerfen|Lokal|Fenster)'};exit 1",
    ].join(";");
    await promisify(execFile)(
      "powershell.exe",
      ["-NoProfile", "-NonInteractive", "-Command", command],
      { windowsHide: true, timeout: 65000 },
    );
    console.log("OK", name);
  }
  try {
    await ui("An ChatGPT senden");
    await ui("Quellen und Gedächtnis", true);
    await ui("Datenquellen", true);
    await ui("Markierte Listeneinträge");
    await ui("Assistent öffnen", true);
    await ui("KI und Sprache", true);
    await ui("Zurück", true);
    assert.deepEqual(pages, ["assistant", "settings"]);
    await ui("Gestaltung und Ton", true);
    await ui("Profil und Skills", true);
    await ui("Meine Codex-Skills prüfen", true);
    await ui("Vorschlag übernehmen");
    // Checking a suggested style must not apply it without confirmation.
    await ui("Zurück", true);
    await ui("Darstellung", true);
    await ui("Stil bei KI-Entwürfen verwenden", "toggle");
    await ui("Zurück", true);
    await ui("Gestaltung und Ton", true);
    surface.focus();
    await ui("Vorschläge aktivieren", true);
    await ui("Bereit · Auswahl markieren");
    surface.focus();
    await wait(550);
    assert(surface.isFocused());
    await host.answer(
      "| Region | Umsatz |\n| --- | ---: |\n| Nord | 12,5 |\n| Süd | 28 |",
      "Erstelle eine Präsentation",
    );
    await ui("2 Zeilen · 1 Datenreihe · nur lokal");
    await ui("Original", true);
    await ui("Nur lokal");
    assert.equal(calls, 0);
    surface.focus();
    await host.answer(text, "Erstelle eine Präsentation");
    await ui("Folie mit Stichpunkten");
    await ui("Aus Opensky");
    assert.equal(calls, 0);
    await ui("Mit ChatGPT", true);
    await ui(live ? "Original" : "ChatGPT · FixtureModel");
    assert.equal(calls, 1);
    if (!live) {
      await ui("Parallel vorbereiten", true);
      await ui("Parallel arbeiten");
      await ui("Mail", true);
      await ui("Mit ChatGPT", true);
      await ui("KI stoppen");
      await ui("Dein Beitrag zum Entwurf", "note");
      await ui("Im Hintergrund", true);
      await ui("Parallele Arbeit öffnen");
      surface.focus();
      await surface.webContents.executeJavaScript(`
        {
          const draft=document.createElement("textarea");
          document.body.replaceChildren(draft);
          draft.value="Teil A · eigener Text";
          draft.focus();
          draft.setSelectionRange(6,9);
        }
      `);
      assert(surface.isFocused());
      assert.equal(calls, 2);
      releaseParallel();
      await wait(800);
      assert(surface.isFocused());
      assert.deepEqual(
        await surface.webContents.executeJavaScript(
          "[document.activeElement.value,document.activeElement.selectionStart,document.activeElement.selectionEnd]",
        ),
        ["Teil A · eigener Text", 6, 9],
      );
      await ui("Parallele Arbeit öffnen", true);
      await ui("KI-Entwurf", true);
      await ui("KI-Entwurf bearbeiten", "revise");
      await ui("Mail", true);
      await ui("KI-Entwurf", true);
      await ui("KI-Entwurf bearbeiten", "checkRevision");
      await ui("Speichern unter …");
      await ui("Dein Beitrag zum Entwurf", "checkNote");
      assert.equal(calls, 2);
      await ui("Parallele Arbeit löschen", true);
      await ui("Zum Löschen erneut klicken");
      await ui("Parallele Arbeit löschen", true);
    }
    host.pause();
    await ui("Vorschläge pausiert");
    await ui("GhostCursor beenden", true);
    assert.equal(pages.at(-1), "quit");
  } finally {
    host.close();
    const [code] = await exited;
    assert.equal(code, 0);
    surface.destroy();
  }
}
check()
  .then(() => app.exit(0))
  .catch((e) => {
    console.error(e.stdout, e.message);
    app.exit(1);
  });
