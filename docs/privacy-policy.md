<!--
Legally reviewed. Checked against the code on 2026-12-27.

Before publishing: confirm the public address and phone are ones you are happy to show (a PO box keeps a home address private).
If publishing is later than December 29, 2026, update the effective date.

Decide:
- Name: "Ski Safety Adventure", as on the menu logo. Use the same name on the store page.

Before publishing:
- Have someone qualified check it, above all "Children" (COPPA, GDPR, Canada / Quebec).
- Cleanup job: on since 2026-12-27 (private repo ski-safety-cleanup). Check now and then that it still runs.
- Firebase console: firestore.rules must be published there, or "each account can open only its own backup" is wrong.
- Web: a build made on 2026-12-23 contacted no other server in 20 s on the main menu. Repeat with the final build.

Before the Android version:
- The Firebase packages pull in Google Analytics (Assets/Firebase/Editor/*Dependencies.xml). Set
  firebase_analytics_collection_deactivated = true in the manifest and check the AD_ID permission is gone,
  or "What we don't do" is wrong for Android.
- ProjectSettings has submitAnalytics: 1 (Unity hardware statistics). Check the APK's traffic, not only the setting.
- Google Play wants a web link for account deletion: use this page's "Delete your account" section.
-->

# Privacy Policy: Ski Safety Adventure

Effective date: December 29, 2026

This policy covers the game Ski Safety Adventure (the "Game") on the web and on Android. The Game is made by Yuhao He, a sole proprietor in Ontario, Canada ("we"), who is the data controller.

- Name: Yuhao He
- Address: 421 Kilmarnock Way, Ottawa, ON K2J 0M6, Canada
- Email: skisafetyadventure@gmail.com
- Phone: +1 613-266-8929
- Person in charge of privacy: Yuhao He, owner (use the contact details above)

## In short

- The Game can be played without an account. Players and progress then stay on your device.
- A grown-up can choose to create an account to back up progress online. Only then do we receive an email address, and the saved players when the grown-up presses "Back up now".
- The Game has no ads and no in-app purchases, and we do not sell data.

## What is kept on your device

- **Players:** animal avatar, optional name, age group (4–7 or 8–10), language, stars, unlocked items, outfit, skin tone, chosen character and game settings.
- **Grown-ups' lock:** the PIN, stored only in scrambled (hashed) form.
- **If you sign in:** your email address, your account ID, a sign-in token, and a hashed form of your password for checking the lock offline.
- **A safety copy** of the previous save, in case the save file is damaged.

On the web this is kept in your browser's storage. It is needed for the Game to work and is not used to track you.

A grown-up can also copy a **save code** in the settings to move players to another device. It contains the player information above and the hashed PIN, but no email address or password. It goes nowhere unless you send it, and anyone who has it can read it, so keep it private.

## What is sent online if a grown-up makes an account

- **Email address and password**, to create the account, sign in and reset the password. Google's Firebase Authentication handles them. It also records technical data such as your IP address and browser type, to prevent abuse. We cannot see your password.
- **The backup:** the player information listed above and the time of the backup. It is sent only when you press "Back up now", and each backup replaces the one before. It does not include the grown-ups' PIN, your email address or your password. It is stored in Google's Cloud Firestore under your account ID. We can technically open backups, and do so only to answer your request or fix a problem.

We use this only to run the account, and to back up and restore progress. Where the GDPR applies, our legal basis is providing the service you asked for (contract), and consent where the law requires it.

## Children

The Game is made for children aged 4 to 10. Children do not need an account or a name to play.

- Accounts, player names and settings are in a grown-ups' area behind a lock. Please do not give your child the PIN or password.
- Accounts are for parents and guardians only, using their own email address.
- The name is optional. We suggest a nickname rather than a full name.
- A backup can contain a child's optional name, age group and progress. It is sent only from the grown-up's account.
- We do not ask children for personal information, and children cannot contact anyone or publish anything through the Game.

A parent or guardian can ask to see, correct or delete this information, or stop its use. The quickest way is in the Game: use the grown-ups' area, or follow the steps in [Delete your account](#delete-your-account). If that doesn't work, or you think a child made an account without permission, write to skisafetyadventure@gmail.com. We reply within 30 days.

## What we don't do

- We show no ads and use no advertising trackers.
- We do not use analytics to follow how you or your child play.
- We do not ask for location, contacts, photos, camera or microphone.
- We do not send marketing emails. Account emails, such as password resets, are sent only when needed.
- We make no automated decisions with legal or similar effects.

On some phones the browser may ask to allow motion sensors. Motion readings stay on the device.

Most lines are recordings that come with the Game. For the others, the Game may ask your device or browser to read the text aloud with its own built-in voice. That voice is made and run by the company behind your device, browser or voice software (such as Apple, Google or Microsoft), not by us. Some built-in voices work online, so that company may receive the text of the line, under its own privacy policy. We do not run these voice services or receive anything from them. The text is the Game's own wording and never contains your child's name.

## Other companies involved

- **Google (Firebase Authentication and Cloud Firestore)** runs the accounts and backups for us. Firebase Authentication runs in the United States. See [Firebase privacy](https://firebase.google.com/support/privacy) and the [Google Privacy Policy](https://policies.google.com/privacy).
- **Google Play Services** may be used by the Android version. See the [Google Privacy Policy](https://policies.google.com/privacy).
- **GitHub** runs the automatic deletion of unused accounts for us. For that it briefly processes account IDs and dates of last use. See the [GitHub Privacy Statement](https://docs.github.com/en/site-policy/privacy-policies/github-privacy-statement).
- **itch.io** hosts the web version and handles visits to its site under its own [privacy policy](https://itch.io/docs/legal/privacy-policy).

We share information with others only as described here, or when the law requires it.

These companies may process data outside your country, including in the United States. Where the law requires it, transfers rely on safeguards such as the European Commission's Standard Contractual Clauses.

## How long we keep it

- **On your device:** until you delete the player, clear the browser's storage or uninstall the Game. A deleted player can remain in the safety copy until the Game next saves. Browsers may also clear the storage themselves.
- **After signing out:** your email address and the hashed password stay on the device, because the password still opens the grown-ups' lock. To remove them, choose "Use PIN instead" in the grown-ups' settings.
- **Backup:** until you delete the account, make a new backup, or stop using the account (see below). Deleting a player on your device does not remove it from the backup: press "Back up now" afterwards.
- **Account:** until you delete it, or until it has not been used online for 24 months. We then delete the account and its backup automatically, without a reminder. Signing in, backing up or restoring counts as use; playing alone may not. Players on your device stay.

We keep the backup only so that you can restore your players, and the email address only to run your account.

## Delete your account

1. In the Game's main menu, choose **Account** and open the grown-ups' lock.
2. Sign in if asked, then choose **Delete account**.
3. Choose **Continue**, type your password and choose **Delete forever**.

This deletes the online backup and then the account. Players on the device stay until you delete them there.

Forgot your password? Reset it from the sign-in screen first, then follow the steps above. If that doesn't work or you cannot open the Game, write to skisafetyadventure@gmail.com from the account's email address. Once we have checked that the account is yours, we will delete it and its backup within 30 days.

Google says it keeps logged IP addresses for a few weeks, and removes deleted sign-in data from its live and backup systems within 180 days.

## Security

Data is encrypted while it is sent, and each account can open only its own backup. No system is perfectly secure. If a breach affects your data, we will tell you and the authorities as the law requires.

## Your rights

Depending on where you live, you may have the right to access, correct, delete, restrict or receive a copy of your personal data, to object to its use, and to withdraw consent at any time. Write to skisafetyadventure@gmail.com. We may need to check that the account is yours, and we will not treat you differently for asking.

You can also complain to your data protection authority: [EU and EEA list](https://www.edpb.europa.eu/about-edpb/our-members_en), [UK](https://ico.org.uk), [Canada](https://www.priv.gc.ca/en/), [Quebec](https://www.cai.gouv.qc.ca/). California residents have the right to know, correct and delete their personal information. We do not sell it or share it for cross-context behavioural advertising.

## Changes

We will post any new version here with a new effective date. If a change needs your consent, we will ask for it first.

## Contact

Yuhao He, skisafetyadventure@gmail.com, +1 613-266-8929
