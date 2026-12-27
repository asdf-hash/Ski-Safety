"use strict";
const test = require("node:test");
const assert = require("node:assert");
const { cutoff, isUnused, sweep } = require("../cleanup");

const NOW = Date.parse("2028-12-27T04:00:00Z");
const user = (uid, lastRefreshTime, lastSignInTime, creationTime = "2025-01-01T00:00:00Z") =>
  ({ uid, metadata: { lastRefreshTime, lastSignInTime, creationTime } });

function fake(users, { failBackup, changed = {} } = {}) {
  const log = [];
  return {
    log,
    auth: {
      listUsers: async (n, page) => { const i = Number(page || 0); return { users: users.slice(i, i + 2), pageToken: i + 2 < users.length ? String(i + 2) : undefined }; },
      getUser: async (uid) => { if (changed[uid] === null) throw Object.assign(new Error("gone"), { code: "auth/user-not-found" }); return changed[uid] || users.find((u) => u.uid === uid); },
      deleteUser: async (uid) => { log.push("account " + uid); },
    },
    deleteBackup: async (uid) => { if (uid === failBackup) throw Object.assign(new Error("no " + uid), { code: 14 }); log.push("backup " + uid); },
  };
}

test("24 months, by the calendar", () => {
  assert.equal(new Date(cutoff(NOW)).toISOString(), "2026-12-27T04:00:00.000Z");
  assert.equal(new Date(cutoff(Date.parse("2028-02-29T00:00:00Z"))).toISOString(), "2026-02-28T00:00:00.000Z");
});

test("the newest sign of life counts; unknown is kept", () => {
  assert.equal(isUnused(user("a", null, "2026-12-26T00:00:00Z"), NOW), true);
  assert.equal(isUnused(user("b", null, "2026-12-28T00:00:00Z"), NOW), false);
  assert.equal(isUnused(user("c", "2028-01-01T00:00:00Z", "2025-01-01T00:00:00Z"), NOW), false, "still refreshing its sign-in");
  assert.equal(isUnused(user("d", null, null, "2028-01-01T00:00:00Z"), NOW), false, "new, never signed in again");
  assert.equal(isUnused({ uid: "e", metadata: {} }, NOW), false);
});

test("deletes the backup before the account, over all pages, and nobody else", async () => {
  const f = fake([user("old1", null, "2025-02-01"), user("new1", null, "2028-02-01"), user("new2", null, "2028-02-01"), user("new3", null, "2028-02-01"), user("old2", null, "2025-02-01")]);
  const r = await sweep({ ...f, now: NOW });
  assert.deepEqual(f.log, ["backup old1", "account old1", "backup old2", "account old2"]);
  assert.deepEqual([r.checked, r.unused, r.deleted, r.failed], [5, 2, 2, 0]);
});

test("a failed backup keeps its account, the others go on, and no account id is logged", async () => {
  const f = fake([user("old1", null, "2025-02-01"), user("old2", null, "2025-02-01")], { failBackup: "old1" });
  const r = await sweep({ ...f, now: NOW });
  assert.deepEqual(f.log, ["backup old2", "account old2"]);
  assert.equal(r.failed, 1);
  assert.ok(!JSON.stringify(r).includes("old1"));
});

test("someone who signs in, or deletes their account, during the run is left alone", async () => {
  const f = fake([user("back", null, "2025-02-01"), user("gone", null, "2025-02-01")], { changed: { back: user("back", null, "2028-12-27"), gone: null } });
  const r = await sweep({ ...f, now: NOW });
  assert.deepEqual(f.log, []);
  assert.equal(r.failed, 0);
});

test("never more than the limit in one run", async () => {
  const f = fake([1, 2, 3, 4, 5].map((i) => user("u" + i, null, "2025-02-01")));
  const r = await sweep({ ...f, now: NOW, max: 2 });
  assert.deepEqual([r.unused, r.deleted], [5, 2]);
});
