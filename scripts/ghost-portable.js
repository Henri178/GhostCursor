// On Windows the NSIS 1.2.1 batch wrapper loses quoting in -X arguments.
// Ask the pinned electron-builder toolset for its native compiler directory.
const { getMakeNsisPath } = require("app-builder-lib/out/toolsets/windows");
const { execFileSync } = require("node:child_process");
const { dirname, basename, join } = require("node:path");
const { existsSync } = require("node:fs");
const { build } = require("../package.json");

async function portable() {
  if (process.platform !== "win32") throw Error("Build on Windows x64");
  const tool = await getMakeNsisPath(build.toolsets.nsis);
  const env = { ...process.env };
  if (basename(tool.path).toLowerCase() === "makensis.cmd") {
    const dir = join(dirname(tool.path), "windows");
    if (!existsSync(join(dir, "Bin", "makensis.exe")))
      throw Error("Missing native NSIS compiler");
    env.ELECTRON_BUILDER_NSIS_DIR = dir;
  }
  execFileSync(
    process.execPath,
    [
      require.resolve("electron-builder/cli.js"),
      "--win",
      "portable",
      "--x64",
      "--publish",
      "never",
      "--config.appId=app.ghostcursor.windows",
      "--config.extraMetadata.ghostPortable=true",
      "--config.win.signAndEditExecutable=false",
      "--config.portable.artifactName=GhostCursor-Opensky-x64.exe",
    ],
    { env, stdio: "inherit" },
  );
}
portable().catch((e) => {
  console.error(e.message);
  process.exitCode = 1;
});
