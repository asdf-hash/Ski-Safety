"use strict";

/** Accounts unused for this long are deleted. Docs/privacy-policy.md promises this number: change both. */
const UNUSED_MONTHS = 24;
/** Most accounts deleted in one run, so a mistake can never empty the project in a day. The rest wait for the next run. */
const MAX_PER_RUN = 100;

/** The day UNUSED_MONTHS before now (UTC). */
function cutoff(now) {
  const d = new Date(now);
  const day = d.getUTCDate();
  d.setUTCMonth(d.getUTCMonth() - UNUSED_MONTHS);
  if (d.getUTCDate() !== day) d.setUTCDate(0);   // 29 February -> 28 February
  return d.getTime();
}

/** When the account was last used: the newest of its last token refresh, sign-in and creation. Null = unknown. */
function lastUsed(user) {
  const m = user.metadata || {};
  const times = [m.lastRefreshTime, m.lastSignInTime, m.creationTime].map((t) => Date.parse(t || "")).filter(Number.isFinite);
  return times.length ? Math.max(...times) : null;
}

function isUnused(user, now) {
  const t = lastUsed(user);
  return t !== null && t < cutoff(now);   // unknown = keep
}

/**
 * Deletes the backup, then the account (the same order as in the game), of everyone unused for UNUSED_MONTHS.
 * `auth` = Admin SDK Auth, `deleteBackup(uid)` deletes users/{uid}. A failed one is tried again the next day.
 */
async function sweep({ auth, deleteBackup, now = Date.now(), max = MAX_PER_RUN }) {
  const found = [];
  let checked = 0, page;
  do {
    const r = await auth.listUsers(1000, page);
    checked += r.users.length;
    for (const u of r.users) if (isUnused(u, now)) found.push(u.uid);
    page = r.pageToken;
  } while (page);

  const result = { checked, unused: found.length, deleted: 0, failed: 0, errors: [] };
  for (const uid of found.slice(0, max)) {
    try {
      if (!isUnused(await auth.getUser(uid), now)) continue;   // came back while this was running
      await deleteBackup(uid);
      await auth.deleteUser(uid);
      result.deleted++;
    } catch (e) {
      if (e && e.code === "auth/user-not-found") continue;   // deleted by its owner meanwhile
      result.failed++;
      result.errors.push((e && e.code) || "unknown");   // the code only: messages can hold an account id
    }
  }
  return result;
}

module.exports = { UNUSED_MONTHS, MAX_PER_RUN, cutoff, lastUsed, isUnused, sweep };
