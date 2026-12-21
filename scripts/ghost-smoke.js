// Starts the published desktop window in the default paused state. Never
// activates Office observation. No pre-existing instance should be running.
const { spawn, execFileSync } = require("node:child_process");
const assert = require("node:assert/strict");
const { once } = require("node:events");
const path = require("node:path");
const { ghostHost } = require("../app/ghost");

async function smoke() {
  assert.equal(process.platform, "win32");
  const root = path.resolve(
    process.argv[2] ?? "ghost/bin/Release/net10.0-windows/publish",
  );
  let child;
  const host = ghostHost(
    root,
    () => {},
    (...args) => (child = spawn(...args)),
  );
  assert.equal(host.status(), "ready");
  host.open();
  assert.equal(host.status(), "open");
  const finished = once(child, "exit");
  const timeout = setTimeout(() => {
    child.stdin.end();
    console.error("GhostCursor did not exit after close");
    process.exitCode = 1;
  }, 30000);
  try {
    assert.ok(Number.isInteger(child.pid));
    execFileSync(
      "powershell.exe",
      [
        "-NoProfile",
        "-NonInteractive",
        "-Command",
        "$ErrorActionPreference='Stop'; $p=Get-Process -Id " +
          child.pid +
          "; for($i=0;$i -lt 100;$i++){ $p.Refresh(); if($p.HasExited){break}; if($p.MainWindowHandle -ne 0 -and $p.MainWindowTitle -eq 'GhostCursor'){exit 0}; Start-Sleep -Milliseconds 150 }; exit 1",
      ],
      { windowsHide: true, timeout: 22000 },
    );
    host.pause();
    console.log("GhostCursor window confirmed");
  } finally {
    host.close();
    const [code] = await finished;
    clearTimeout(timeout);
    assert.equal(code, 0);
    assert.equal(host.status(), "ready");
    console.log("GhostCursor host shutdown confirmed");
  }
}

smoke().catch((error) => {
  console.error(error);
  process.exitCode = 1;
});
