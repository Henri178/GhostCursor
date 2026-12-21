const { execFileSync } = require("node:child_process");

if (process.platform === "win32") {
  execFileSync(
    "dotnet",
    [
      "publish",
      "ghost/GhostCursor.csproj",
      "-c",
      "Release",
      "--no-self-contained",
    ],
    { stdio: "inherit" },
  );
}
