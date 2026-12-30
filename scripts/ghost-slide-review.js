// Explicit Windows acceptance run using new local Office documents.
// Only the test driver's literal directions can request a preview.
const assert = require("node:assert/strict");
const { spawn } = require("node:child_process");
const { once } = require("node:events");
const { createInterface } = require("node:readline");
const path = require("node:path");
const fs = require("node:fs");
const { ghostHost, slideDirection } = require("../app/ghost");

async function main() {
  assert.equal(process.platform, "win32");
  assert.equal(process.argv[2], "--office-test");
  const base = path.resolve("../work/field");
  fs.mkdirSync(base, { recursive: true });
  const folder = fs.mkdtempSync(path.join(base, "review-"));
  const out = path.join(folder, "office");
  let child;
  const root = path.resolve(
    process.argv[3] || "ghost/bin/Release/net10.0-windows/publish",
  );
  const host = ghostHost(
    root,
    () => {},
    (file, args, opts) => {
      child = spawn(file, args, {
        ...opts,
        env: { ...opts.env, APPDATA: folder, LOCALAPPDATA: folder },
      });
      return child;
    },
    undefined,
    {
      describe: () => ({ provider: "here" }),
      connect: () => null,
      navigate: () => {},
      generate: () => assert.fail("Unexpected model request"),
    },
  );
  host.open();
  assert(child);
  const closed = once(child, "exit");
  const exe = path.resolve(
    "ghost/Tests/bin/Release/net10.0-windows/GhostChecks.exe",
  );
  console.log("Run", path.basename(folder));
  try {
    const driver = spawn(exe, ["--field-review", out, String(child.pid)], {
      stdio: ["ignore", "pipe", "inherit"],
    });
    let commands = 0;
    createInterface({ input: driver.stdout }).on("line", (line) => {
      console.log(line);
      if (line === "CLOSE COMPANION") host.close();
      if (!line.startsWith("LOCAL ")) return;
      const direction = slideDirection(line.slice(6));
      if (
        [
          "job:1",
          "job:2",
          "job:1:target-word",
          "target-excel",
          "park",
          "resume",
          "mail",
        ].includes(direction) &&
        host.job(direction)
      )
        commands++;
      if (
        ["excel", "excel-table"].includes(direction) &&
        host.textReview(direction)
      )
        commands++;
      if ([-1, 1, 2].includes(direction) && host.slides(direction)) commands++;
      if (direction === -2 && host.slides(-1, true)) commands++;
    });
    const [code] = await once(driver, "exit");
    assert.equal(code, 0);
    assert.equal(commands, 22);
  } finally {
    host.close();
    await closed;
  }
}
main().catch((e) => {
  console.error(e.message);
  process.exitCode = 1;
});
