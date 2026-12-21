const test = require("node:test");
const assert = require("node:assert/strict");
const { EventEmitter } = require("node:events");
const { ghostHost } = require("../app/ghost");

test("GhostCursor starts on demand and passes only lifecycle commands", () => {
  const calls = [];
  const input = [];
  const host = ghostHost(
    "fixture",
    () => {},
    (exe, args, options) => {
      const child = new EventEmitter();
      child.stdin = Object.assign(new EventEmitter(), {
        writable: true,
        write(line) {
          input.push(line);
        },
      });
      calls.push({ exe, args, options, child });
      return child;
    },
    () => true,
  );
  assert.equal(host.status(), "ready");
  assert.equal(calls.length, 0);
  host.open();
  host.open();
  assert.equal(calls.length, 1);
  assert.equal(host.status(), "open");
  assert.deepEqual(calls[0].args, ["--opensky"]);
  assert.equal(calls[0].options.shell, false);
  assert.deepEqual(calls[0].options.stdio, ["pipe", "ignore", "ignore"]);
  assert.equal("OPENAI_API_KEY" in calls[0].options.env, false);
  host.pause();
  host.close();
  assert.deepEqual(input, ["pause\n", "close\n"]);
  calls[0].child.emit("exit", 0);
  assert.equal(host.status(), "ready");
  host.open();
  calls[1].child.emit("error", new Error("unavailable"));
  assert.equal(host.status(), "ready");
});
test("no companion entry without a Windows build", () => {
  const host = ghostHost(
    "fixture",
    () => {},
    () => assert.fail("unexpected launch"),
    () => false,
  );
  assert.equal(host.status(), null);
  host.open();
});
