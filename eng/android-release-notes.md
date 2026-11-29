**Install on Android 7 or later** using `DrinkWater-Android.apk` on a compatible 64-bit device.
The app opens in English. Choose **SK** to switch to Slovak.

If you already use a Debug build, open **More → Export and back up history** and
save a JSON backup before uninstalling it. A Release build uses a different
signing key. After installing, restore the backup and enable your reminders again.
The JSON backup excludes the health questionnaire.

- `DrinkWater-Android.apk` is the signed Android installer. The signing certificate's SHA-256 fingerprint is `CF:BA:A6:AB:52:8A:F0:DB:0B:74:E6:A6:FE:45:AC:B7:5C:60:B5:56:77:29:5B:08:6E:3A:E2:ED:5E:B7:5C:2C`.
- `DrinkWater-GooglePlay.aab` is the upload-signed bundle for the publisher's Google Play Console.
- `SHA256SUMS` lists the SHA-256 digest of each download. On Windows, run `Get-FileHash .\DrinkWater-Android.apk` to check your copy.

Android or your browser may warn about apps installed from outside Google Play.
Keep Play Protect enabled. On a managed phone, ask the administrator to approve the app.
