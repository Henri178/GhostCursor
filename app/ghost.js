const { spawn } = require("node:child_process");
const { existsSync } = require("node:fs");
const path = require("node:path");

// Narrow, one-way control. No document, clipboard, speech or model data
// crosses this boundary. The companion asks locally before reading selections.
function ghostHost(root, refresh, launch = spawn, exists = existsSync) {
  const exe = path.join(root, "GhostCursor.exe");
  let child;
  function send(message) {
    if (child?.stdin.writable) child.stdin.write(message + "\n");
  }
  return {
    status: () => (child ? "open" : exists(exe) ? "ready" : null),
    pause: () => send("pause"),
    close: () => send("close"),
    open() {
      if (child || !exists(exe)) return;
      const env = {};
      for (const key of [
        "SystemRoot",
        "TEMP",
        "TMP",
        "USERPROFILE",
        "APPDATA",
        "LOCALAPPDATA",
        "ProgramFiles",
        "ProgramFiles(x86)",
        "ProgramData",
        "DOTNET_ROOT",
      ]) {
        if (process.env[key]) env[key] = process.env[key];
      }
      const launched = launch(exe, ["--opensky"], {
        cwd: root,
        env,
        stdio: ["pipe", "ignore", "ignore"],
        shell: false,
      });
      child = launched;
      const forget = () => {
        if (child !== launched) return;
        child = null;
        refresh();
      };
      launched.stdin.on("error", () => {});
      launched.once("error", forget);
      launched.once("exit", forget);
      refresh();
    },
  };
}

module.exports = { ghostHost };
