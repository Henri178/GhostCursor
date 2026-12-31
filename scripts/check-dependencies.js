// npm's automatic peer installation also pulls in Squirrel.Windows. We ship
// NSIS, so .npmrc leaves peer installation to us. Check every other peer.
const { spawnSync } = require("node:child_process");
const { readFileSync } = require("node:fs");
const { join } = require("node:path");
const { checkProject, checkRuntimeVersions } = require("./check-lockfile");

checkProject();
checkRuntimeVersions((file) => readFileSync(join(__dirname, "..", file)));

const result = spawnSync(
  process.execPath,
  [process.env.npm_execpath, "ls", "--all", "--json"],
  { encoding: "utf8" },
);
if (result.error) throw result.error;
const tree = JSON.parse(result.stdout);
const problems = tree.problems || [];
const unexpected = problems.filter(
  (p) =>
    !/^missing: electron-builder-squirrel-windows@[^,]+, required by app-builder-lib@\S+$/.test(
      p,
    ),
);
if (unexpected.length) throw Error(unexpected.join("\n"));
if (
  result.status !== 0 &&
  !(tree.error?.code === "ELSPROBLEMS" && problems.length)
)
  throw Error(result.stderr || "npm could not inspect the dependency tree.");
console.log("Checked lockfile integrity metadata and installed dependencies.");
