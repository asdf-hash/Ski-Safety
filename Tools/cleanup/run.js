"use strict";

// Started every day by .github/workflows/cleanup-unused-accounts.yml. The repo is public, so its logs are too:
// print only whether it worked, never accounts, how many there are, or an error's text (it can name an account).
const { initializeApp, cert } = require("firebase-admin/app");
const { getAuth } = require("firebase-admin/auth");
const { getFirestore } = require("firebase-admin/firestore");
const { sweep } = require("./cleanup");

function key() {
  const text = process.env.FIREBASE_KEY;
  if (!text) throw Object.assign(new Error(), { code: "the secret FIREBASE_KEY is missing" });
  try {
    const k = JSON.parse(text);
    return { credential: cert(k), projectId: k.project_id };
  } catch {
    throw Object.assign(new Error(), { code: "the secret FIREBASE_KEY is not a complete key file" });
  }
}

async function main() {
  initializeApp(key());
  const users = getFirestore().collection("users");
  // proves the key may delete backups before any account is touched; no account can have this id
  await users.doc("cleanup-access-check").delete();
  const r = await sweep({ auth: getAuth(), deleteBackup: (uid) => users.doc(uid).delete() });
  if (r.failed > 0) throw Object.assign(new Error(), { code: "some accounts could not be deleted: " + [...new Set(r.errors)].join(", ") });
  console.log("Cleanup finished: everything worked.");
}

main().catch((e) => {
  console.error("Cleanup failed: " + ((e && e.code) || "unknown error"));
  process.exitCode = 1;
});
