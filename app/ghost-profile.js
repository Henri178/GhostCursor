// No chat history, file paths, executable skills or free-form instructions
// leave this process. A capability is not evidence of an aesthetic preference.
const { Server } = require("./codex");
const { createHmac, randomBytes } = require("node:crypto");
const { readFileSync, writeFileSync } = require("node:fs");
const { join } = require("node:path");
const { tmpdir } = require("node:os");

function namespace(directory, account) {
  // A workspace account may be shared. Require a person-specific identifier.
  const identity = account.userId || account.email;
  if (typeof identity !== "string" || !identity.trim()) return null;
  const file = join(directory, "ghost-profile-v1.salt");
  try {
    writeFileSync(file, randomBytes(32), { flag: "wx", mode: 0o600 });
  } catch (e) {
    if (e.code !== "EEXIST") throw e;
  }
  const salt = readFileSync(file);
  if (salt.length !== 32) throw Error("profile unavailable");
  return createHmac("sha256", salt)
    .update(
      JSON.stringify([
        account.userId ? identity.trim() : identity.trim().toLowerCase(),
        account.accountId ?? null,
        account.workspaceId ?? null,
      ]),
    )
    .digest("hex");
}

function designHints(data) {
  const areas = new Set(),
    looks = new Set(),
    counts = new Set(),
    tones = new Set();
  for (const entry of data ?? [])
    for (const skill of entry?.skills ?? []) {
      if (skill?.enabled !== true || typeof skill.name !== "string") continue;
      const name = skill.name.slice(0, 120);
      const description =
        typeof skill.description === "string"
          ? skill.description.slice(0, 2048)
          : "";
      const text = name + " " + description;
      if (/presentation|slide deck|powerpoint|präsentation/i.test(text))
        areas.add("Slides");
      if (/spreadsheet|excel|table design|tabellen/i.test(text))
        areas.add("Table");
      if (/mail|correspondence/i.test(name)) areas.add("Reply");
      if (/design|typography|layout/i.test(name)) areas.add("Design");
      // Match explicit user-scoped preferences only. Discard conflicting values.
      if (
        skill.scope !== "user" ||
        !/design|präsentation|presentation|slides|mail|ghostcursor|briefing|typography/i.test(
          name,
        )
      )
        continue;
      for (const [, value] of description.matchAll(
        /\b(?:stil|style|look)\s*[:=]\s*(editorial|studio|office)\b/gi,
      ))
        looks.add({ editorial: 1, studio: 2, office: 0 }[value.toLowerCase()]);
      for (const [, n] of description.matchAll(
        /\b(?:max(?:imum)?\.?|maximal|höchstens|at most|up to|bis zu)\s*([345])\s*(?:bullet(?: points)?s?|kernaussagen|punkte|stichpunkte)\b/gi,
      ))
        counts.add(Number(n));
      for (const [, tone] of description.matchAll(
        /\b(?:ton|tone|anrede)\s*[:=]\s*(förmlich|formal|sie|persönlich|informal|du)\b/gi,
      ))
        tones.add(/^(förmlich|formal|sie)$/i.test(tone));
    }
  const only = (set) => (set.size === 1 ? [...set][0] : undefined);
  return {
    areas: [...areas].sort(),
    look: only(looks),
    points: only(counts),
    formal: only(tones),
  };
}

async function profile(directory, scan = false, Transport = Server) {
  const server = new Transport();
  const timeout = setTimeout(() => server.close("profile timeout"), 15000);
  try {
    let key;
    if (
      !(await server.account((account) => {
        key = namespace(directory, account);
      })) ||
      !key
    )
      return null;
    if (!scan) return { key };
    const result = await server.request("skills/list", {
      cwds: [tmpdir()],
      forceReload: true,
    });
    return { key, ...designHints(result?.data) };
  } finally {
    clearTimeout(timeout);
    server.close();
  }
}

module.exports = { profile, namespace, designHints };
