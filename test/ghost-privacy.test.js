const test = require("node:test");
const assert = require("node:assert/strict");
const { checkBytes } = require("../scripts/ghost-privacy");

test("block debug paths and possible release credentials without revealing the match", () => {
  for (const example of [
    String.raw`D:\Users\fixture\project\file.dll`,
    "/home/fixture/build",
    "app.pdb",
    "ghp_" + "q".repeat(36),
  ]) {
    for (const encoding of ["utf8", "utf16le"]) {
      const buf = Buffer.concat([
        Buffer.from([1]),
        Buffer.from(example, encoding),
      ]);
      assert.throws(
        () => checkBytes(buf),
        (error) =>
          error.message.includes("possible secret") &&
          !error.message.includes(example),
      );
    }
  }
  assert.doesNotThrow(() => checkBytes(Buffer.from("GhostCursor.dll")));
});
