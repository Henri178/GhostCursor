// Check the exact allowlisted companion files going into the portable app.
// Fail closed without logging a matched value or an absolute path.
const { readFileSync } = require("node:fs");
const { join } = require("node:path");

function checkBytes(bytes) {
  const pattern =
    /[a-z]:[\\/]+users[\\/]+|\/(?:Users|home)\/[^\0\s/]+\/|\.pdb\b|-----BEGIN (?:OPENSSH |RSA |EC )?PRIVATE KEY-----|gh[pousr]_[a-z0-9]{35,}|github_pat_[a-z0-9_]{40,}|sk-(?:proj-|svcacct-)?[a-z0-9_-]{35,}/i;
  for (const text of [
    bytes.toString("latin1"),
    bytes.toString("utf16le"),
    bytes.subarray(1).toString("utf16le"),
  ]) {
    // Microsoft ships this fixed build-server path in the .NET apphost stub.
    const normalized = text.replaceAll(
      String.raw`C:\a\_work\1\s\src\runtime\artifacts\obj\win-x64.Release\corehost\apphost\standalone\apphost.pdb`,
      "",
    );
    if (pattern.test(normalized))
      throw Error(
        "Unexpected debug data, local path or possible secret in release",
      );
  }
}

function checkRelease(folder) {
  for (const name of [
    "GhostCursor.dll",
    "GhostCursor.exe",
    "GhostCursor.deps.json",
    "GhostCursor.runtimeconfig.json",
  ])
    checkBytes(readFileSync(join(folder, name)));
}

if (require.main === module)
  checkRelease(process.argv[2] || "ghost/bin/Release/net10.0-windows/publish");
module.exports = { checkRelease, checkBytes };
