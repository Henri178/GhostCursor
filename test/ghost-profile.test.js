const test = require("node:test");
const assert = require("node:assert/strict");
const fs = require("node:fs");
const path = require("node:path");
const os = require("node:os");
const { namespace, designHints, profile } = require("../app/ghost-profile");
const { generate } = require("../app/ghost-model");

function temp(t) {
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), "ghost-test-"));
  t.after(() => fs.rmSync(dir, { recursive: true, force: true }));
  return dir;
}

test("isolated profiles are stable per installation, user and workspace", (t) => {
  const dir = temp(t);
  const a = { email: "first@example.invalid", workspaceId: "demo" };
  const key = namespace(dir, a);
  assert.match(key, /^[0-9a-f]{64}$/);
  assert.equal(key, namespace(dir, a));
  assert.notEqual(key, namespace(temp(t), a));
  assert.notEqual(
    key,
    namespace(dir, { ...a, email: "second@example.invalid" }),
  );
  assert.notEqual(key, namespace(dir, { ...a, workspaceId: "other" }));
  assert.equal(namespace(dir, {}), null);
  assert.equal(namespace(dir, { accountId: "team" }), null);
  assert.notEqual(
    namespace(dir, { ...a, accountId: "team" }),
    namespace(dir, {
      ...a,
      accountId: "team",
      email: "second@example.invalid",
    }),
  );
  assert.equal(fs.readdirSync(dir).length, 1);
});

test("only enabled personal skill hints can suggest a design", async (t) => {
  const dir = temp(t);
  let queries = 0;
  const skill = {
    scope: "user",
    name: "presentation-design",
    enabled: true,
    description:
      "Stil: Editorial, maximal 3 Punkte. Tone: formal. Extra private detail.",
    path: "private-file",
  };
  class Fake {
    async account(callback) {
      callback({ userId: "synthetic-user", accountId: "synthetic-account" });
      return true;
    }
    async request(method) {
      queries++;
      assert.equal(method, "skills/list");
      return {
        data: [
          {
            skills: [
              skill,
              { ...skill, enabled: false, description: "Stil: Studio" },
              { ...skill, scope: "repo", description: "Ton: du" },
            ],
          },
        ],
      };
    }
    close() {}
  }
  const first = await profile(dir, false, Fake);
  assert.equal(queries, 0);
  const scanned = await profile(dir, true, Fake);
  assert.deepEqual(scanned, {
    ...first,
    areas: ["Design", "Slides"],
    look: 1,
    points: 3,
    formal: true,
  });
  assert.equal(queries, 1);
  const conflict = designHints([
    { skills: [skill, { ...skill, description: "Stil: Studio, Ton: du" }] },
  ]);
  assert.equal(conflict.look, undefined);
  assert.equal(conflict.formal, undefined);
  assert.equal(conflict.points, 3);
  assert(!JSON.stringify(scanned).includes("private"));
  assert.equal(
    await profile(
      dir,
      true,
      class extends Fake {
        async account() {
          return false;
        }
      },
    ),
    null,
  );
  assert.equal(queries, 1);
});

test("the optional profile helper never sets a personal preference by itself", () => {
  const file = path.join(
    __dirname,
    "../ghost/skills/ghostcursor-profile/SKILL.md",
  );
  const header = fs.readFileSync(file, "utf8").split(/^---\s*$/m)[1];
  const field = (name) => {
    const value = header.match(new RegExp("^" + name + ": (.+)$", "m"))?.[1];
    assert.ok(value);
    return value;
  };
  const helper = {
    name: field("name"),
    description: field("description"),
    scope: "user",
    enabled: true,
  };
  const scan = (...skills) => designHints([{ skills: [helper, ...skills] }]);
  const { look, points, formal } = scan();
  assert.deepEqual([look, points, formal], [undefined, undefined, undefined]);
  const own = scan({
    ...helper,
    name: "presentation-design",
    description: "Stil = Studio, maximal 4 Punkte",
  });
  assert.deepEqual([own.look, own.points, own.formal], [2, 4, undefined]);
});

test("an account switch blocks the old account's material before any model request", async () => {
  let closed = false;
  class Fake {
    async account(callback) {
      callback({ accountId: "second" });
      return true;
    }
    async request() {
      assert.fail("no request allowed");
    }
    close() {
      closed = true;
    }
  }
  await assert.rejects(
    generate(
      { provider: "chatgpt", matchesAccount: (a) => a.accountId === "first" },
      { text: "Synthetic material", task: "Brief" },
      AbortSignal.timeout(1000),
      { Transport: Fake },
    ),
    /account unavailable/,
  );
  assert.equal(closed, true);
});
