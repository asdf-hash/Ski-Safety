# Cleanup of unused accounts

GitHub runs this every day (`.github/workflows/cleanup-unused-accounts.yml`). It deletes accounts nobody has used online
for 24 months, first the backup (`users/{uid}`), then the account. At most 100 a day; a failed one is tried again the next
day. The privacy policy (`Docs/privacy-policy.md`) promises the 24 months: change both together (`UNUSED_MONTHS` in
`cleanup.js`).

"Used" = the last sign-in or refreshed sign-in. On the web that only happens on sign-in, backup or restore, so a family
that plays without those counts as unused. Their players stay on their device.

The repo is public, so the run logs are too: they only say whether it worked.

## Switch it on (once)

The key lets its holder delete accounts and read backups. Never commit it, post it or send it to anyone.

1. Google Cloud console, with the Firebase project selected > **IAM & Admin > Service Accounts > Create service account**.
   Name: `cleanup`. Give it these two roles and no others:
   - **Firebase Authentication Admin**
   - **Cloud Datastore User**
2. Open the new account > **Keys > Add key > Create new key > JSON**. A file downloads.
3. GitHub repo > **Settings > Secrets and variables > Actions > New repository secret**. Name: `FIREBASE_KEY`. Value: the
   whole text of that file. Then delete the file.
4. With this on the `main` branch: **Actions > Clean up unused accounts > Run workflow**. A green tick means the key works
   and may delete backups (it tries on a backup that does not exist).

## Later

- GitHub switches scheduled runs off after 60 days without activity in a public repo. Switch it on again under
  **Actions > Clean up unused accounts > Enable workflow**.
- "Cleanup failed: 7" = the key lacks a role. "auth/..." = a problem with the accounts part.
- Key leaked? Delete it under Keys (step 2), make a new one, replace the secret.
- If the repo is renamed, change its name in the workflow file, or the job is skipped.

## Test

`cd Tools/cleanup && npm ci && npm test` (no real accounts are touched).
