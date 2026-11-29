# DrinkWater Ritual

Personal hydration tracker with a native Android app written in .NET for Android
(`net10.0-android`) and the original browser/PWA prototype.

Start with the [Android user guide](DrinkWater.Android/README.md#prve-pouzitie)
or [run the PWA locally](#original-pwa-prototype). The two implementations have
separate data and capabilities. [Current architecture and event sequences](docs/ARCHITECTURE.md)
show storage, permissions, backup boundaries and offline behavior.

Both apps open in English on first launch, including on a Slovak phone or browser.
Use **SK / EN** at the top of the screen to switch immediately. Each app remembers
its own choice. Your goal, logged drinks and reminder times carry across languages.
Names and notes you entered keep their original spelling.

## Android app

Download the signed **DrinkWater-Android.apk** from the [latest Android release](https://github.com/Pukac/DrinkWater/releases/latest).
If a Debug version is installed, save a JSON backup before switching. See the
[installation and signing guide](DrinkWater.Android/README.md#inštalácia-testovacej-verzie).

- Daily water goal, quick logging, history and statistics.
- A persistent bottom bar separates Today, History, Profile and More; the home
  screen contains only today's status and quick logging. More contains the goal,
  reminder controls, custom reminders and backups.
- Hydration reminders throughout the day, once in the evening, or off.
- Independent custom reminders with a title, note, multiple times and selected weekdays.
- Local storage, CSV hydration export and JSON backup/restore.

Android system cloud backups and device-to-device app-data transfers are opted out
through the manifest and explicit backup rules. Before uninstalling or changing
phones, create a manual JSON backup. It omits the questionnaire and runtime alarm
state, but includes user-written custom reminder notes. Exported files are not
encrypted; your chosen file provider may sync them to the cloud. See the
[Android privacy and backup guide](DrinkWater.Android/README.md#sukromie-a-systemove-zalohovanie).

Android state changes reload and validate the current stored data within one
serialized read/change/commit operation, so changing reminders does not save an old
screen snapshot over a newer drink. An unreadable or invalid stored state opens a
recovery screen instead of silently creating and saving defaults. The recovery
export is a separate, sensitive format containing the original state strings,
including questionnaire answers; it is not the portable JSON backup and cannot be
imported automatically. See [storage recovery](DrinkWater.Android/README.md#ked-je-ulozisko-poskodene).

Notifications use approximate alarms and can be delayed by Android power saving.
The Android goal estimate is a heuristic without clinical validation. When fluid
restriction, kidney disease or heart disease is marked in the questionnaire,
calculation retains the stored goal and time plan instead of applying an estimate.
The retained goal may be a default or an earlier estimate; it is not endorsed as
medically appropriate. See the Android guide for manual settings and limitations.

Android can display an estimate saved by the previous Slovak version in either
language. It uses the numbers from the submitted questionnaire even if you later
set a different manual goal. Unsupported, older estimate formats still show the
localized empty state and an explanation. The saved plan and history are preserved.

See [Android documentation](DrinkWater.Android/README.md) and
[hydration reminder settings](DrinkWater.Android/REMINDERS.md).

## Build and verification

Install the **.NET SDK 10.0.403** selected by `global.json` (no SDK roll-forward
or previews). For Android, use JDK **21.0.8**, the Android SDK and workload
**36.1.118**. Jan's matching installation is supplied by Visual Studio 2026;
`dotnet` is available at `C:\Program Files\dotnet\dotnet.exe` if it is absent
from PATH. Run commands below from the repository root:

```powershell
dotnet --version
dotnet workload list
dotnet build DrinkWater.Android/DrinkWater.Android.csproj --no-incremental -warnaserror
dotnet run --project verification/ReminderChecks/ReminderChecks.csproj
dotnet run --project verification/DataChecks/DataChecks.csproj
```

To create a self-contained Debug APK for later manual testing (without installing it):

```powershell
dotnet build DrinkWater.Android/DrinkWater.Android.csproj -t:SignAndroidPackage --no-incremental -warnaserror -p:EmbedAssembliesIntoApk=true
dotnet run --project verification/DataChecks/DataChecks.csproj -- --manifest DrinkWater.Android/obj/Debug/net10.0-android/android/AndroidManifest.xml
```

The debug APK is generated in `DrinkWater.Android/bin/Debug/net10.0-android/`.
Build output, local SDK/package caches and signing keys are excluded from Git.
`ReminderChecks` exercises evening/daytime calculations, preserved pending alarms,
custom reminder UTC/DST selection and the 100-item edit limit. `DataChecks` runs the production
data models without Android: local-day rollover and clock changes, history
retention, manual-plan validation, medical-flag goal preservation, JSON backup
compatibility/size limits and Android backup exclusion rules. It also runs the
production `AppStateStore` against an in-memory preferences implementation: stale
screen/receiver updates, competing writers, invalid state, action-token commits,
recovery export and confirmed restore over damaged collections. No Android API
stubs are used. It uses fixed
local timestamps and synthetic data; it does not change the system clock.
UI, notification delivery, reboot recovery and backup file-picker behavior require
validation on an Android device.

To repeat the language check on a disposable Android emulator, install the APK,
leave the app in English and run the following in PowerShell. Supply the serial
from `adb devices` and, if needed, the path to `adb.exe` with `-Adb`.
The test logs one 250 ml drink, switches with an unsaved profile name, restarts
the app and checks the language and intake after switching back.

```powershell
./verification/AndroidLanguage/Test-Language.ps1 -Serial emulator-5554
```

### Toolchain and CI

[`global.json`](global.json) pins the SDK; [`.node-version`](.node-version) records
Node **24.22.1**. Browser tests use Playwright **1.62.1**, axe **4.14.0** and the committed npm
lockfile. The PWA itself remains dependency-free. Upgrade these versions explicitly
and rerun all affected checks; install the pinned SDK if SDK resolution fails rather
than silently retargeting the application.

[`eng/android-workload.json`](eng/android-workload.json) records the complete
compatible manifest inventory observed on Jan's VS 2026 installation, including the
Mono toolchain. On a fresh CLI/CI installation, install only the Android workload:

```powershell
dotnet workload install android --from-rollback-file eng/android-workload.json
```

The rollback file also lists Apple/MAUI manifests to retain the captured version
set; this command does not request those workloads. Workload rollback uses the
[SDK manifest mechanism](https://github.com/dotnet/sdk/blob/main/documentation/general/workloads/workload-rollback.md).
Do not run workload updates against a VS-managed installation merely to execute
tests. Check its manifest version with `dotnet workload list`; update the recorded
set deliberately when changing the supported toolchain. Android SDK dependencies
can be installed on a fresh build host using Microsoft's
[`InstallAndroidDependencies` target](https://learn.microsoft.com/en-us/dotnet/android/getting-started/installation/dependencies),
with explicit SDK/JDK directories. CI does this on its disposable runner.

The local [Verify workflow](.github/workflows/verify.yml) defines:

- .NET reminder/data and Node regression checks on Windows 2025 and Ubuntu 24.04;
- locked Playwright installation and its matching Chromium on Ubuntu;
- Android Debug and Release APK builds with warnings treated as errors, a merged-manifest
  backup check and verification of debugging and permissions in the packaged Release APK on Ubuntu.

It runs on pull requests, main-branch pushes or manual dispatch after the workflow
has been committed/pushed. The verification jobs have read-only contents permission.

The [Android release workflow](.github/workflows/android-release.yml) runs the same
checks for tags such as `android-v1.1.0` before signing. For an update, increment
`ApplicationVersion` (Android version code) and set `ApplicationDisplayVersion`
to the tag's numeric version in the Android project. Push the commit to main and
push the matching tag. The workflow verifies the APK and AAB against their pinned
certificate fingerprints, checks their manifests, and publishes both files with
SHA-256 checksums in a GitHub Release.

The tag-restricted GitHub environment `android-release` stores the base64-encoded
PKCS#12 keystores in `ANDROID_RELEASE_KEYSTORE` and `ANDROID_UPLOAD_KEYSTORE`.
Their respective passwords are `ANDROID_RELEASE_PASSWORD` and `ANDROID_UPLOAD_PASSWORD`.
The APK uses the distribution key. The AAB uses the separate Play upload key.
Keep private backups of both keystores and their passwords. Only the release job
gets write access to release assets. Google Play rollout is a separate publisher action.

The former build warnings were resolved by analyzer-recognized Android API guards,
non-chained dialog setup and SP-to-pixel conversion with `TypedValue.ApplyDimension`.
Only the pre-channel `Notification.Builder` calls retain narrow `CA1422` pragmas:
Android API 24–25 needs them, while API 26+ uses the channel constructor. There is
no project-wide suppression or global `NoWarn`; new build warnings fail the CI
Android build. Notification behavior and large-font rendering still need device QA.
Date-dependent statistics, streaks and age rules accept an optional local timestamp
so domain regressions do not depend on the machine's current date.

## Original PWA prototype

The root `index.html`, `app.js`, `styles.css`, `manifest.json`, `manifest-sk.json`, `sw.js` and
`icon.svg` contain the browser prototype. It has its own local data and logic;
the Android fixes and JSON backup format do not apply to it.

From the repository root, with Node.js installed:

```powershell
node verification/PwaChecks/serve.mjs
```

Open [the local PWA](http://127.0.0.1:4173). Stop the server with Ctrl+C.
Set the process-local `PORT` variable to use another port. This server binds only
to loopback and serves only the seven public PWA files (plus the root HTML alias),
so Git metadata and Android sources are not exposed. No .NET build or npm runtime
dependencies are needed. Service workers require localhost or HTTPS;
opening `index.html` directly as a file does not verify offline functionality.

Actual local PWA at a 390-pixel viewport, using a synthetic 250 ml entry:

![Local PWA showing the daily counter, reminders off and quick logging buttons](docs/images/pwa.png)

### Browser usage and limits

1. Log a drink with a quick-add button. The counter uses the browser's local
   calendar date. It resets on a date change, including in an open page before
   logging or on return to the page. A 30-second reconciliation timer updates
   visible idle pages; sleeping/background pages may update later.
2. Save a manual goal (500–5000 ml), 1–24 reminders and a same-day time range with
   the end after the start. Invalid input keeps the saved plan. The questionnaire
   applies its own prototype wellness estimate; it is not a validated health model.
3. Optionally grant notifications, then click **Spustit pripomienky**. Changing an
   active plan replaces its old timers. **Zastavit** cancels them and displays
   **Vypnute**. Editing a stopped plan does not start it.

With permission granted, the PWA prefers an active service worker's
[`showNotification()`](https://developer.mozilla.org/en-US/docs/Web/API/ServiceWorkerRegistration/showNotification).
The desktop `Notification()` constructor is a guarded fallback; it is
[unsupported in most mobile browsers](https://developer.mozilla.org/en-US/docs/Web/API/Notification/Notification).
Every eligible reminder also writes a non-blocking message in the status region
beside quick water logging. If APIs, permission or registration are unavailable,
that message states that the reminder is only in the open page. It does not open
a modal alert. Permission request failures are also reported there.

The next-time label updates before any asynchronous delivery. Stop, plan replacement,
day/offset change and the five-minute limit are checked again after registration
lookup; a pending lookup cannot send an obsolete reminder afterwards. Stop cannot
retract a notification already submitted to the browser/OS. Using a service-worker
notification does not provide scheduling while the page is closed.

Reminders run only in the current page session. Reloading or reopening the page
starts with reminders off; start them explicitly again. A running session prepares
the next day's remaining times when the local day changes. Past times are not
replayed. Callbacks delayed more than five minutes, belonging to another local
day or an earlier time-zone offset are dropped. Browser suspension and notification
support vary; this is not a dependable background alarm. The native Android app
provides separate background scheduling.

The PWA stores one daily counter and settings in this origin's `localStorage`,
not a multi-day history. A date change, including a backward clock change, resets
the counter; earlier totals cannot be recovered. Older UTC-labelled data is now
compared with the local date. Different ports/origins have separate data. Use one
tab for logging; simultaneous edits across tabs are not coordinated. Clearing site
data removes the counter/settings. If saving fails, the page reports that changes
remain only in memory. Notification text and stored questionnaire notes are rendered
as literal text, including HTML-like input.

### Offline updates and verification

After a successful online visit and service-worker installation, the shell and icon
can load offline. The worker requests fresh public assets online and falls back to
its cache on network/server failure. Updating only `app.js` is therefore picked up
on the next online reload even without a worker version change. An already-open
page is not automatically reloaded; save form edits before reloading, then restart
reminders. Offline users receive the last successfully cached files.

When making incompatible HTML/JS changes, also bump the cache version in `sw.js`
and deliver the complete asset set together. Installation preloads all shell files;
activation removes previous caches for this PWA scope and the original shared
`drinkwater-ritual-v1` cache, while retaining unrelated caches. This follows the
[service-worker lifecycle](https://developer.mozilla.org/en-US/docs/Web/API/Service_Worker_API/Using_Service_Workers).
These instructions describe future delivery; this work does not publish the PWA.

Run the dependency-free, deterministic Node regression suite:

```powershell
node --check app.js
node --check sw.js
node --test verification/PwaChecks/app.test.mjs
```

It executes the actual app script with a synthetic clock, DOM, storage and timers.
It covers language switching, old Slovak estimates, local midnight/DST, stale callbacks, plan edits/Stop/reload, literal text
rendering, invalid plans and storage failures. It also covers worker/desktop delivery,
unsupported constructors, API/permission errors and asynchronous Stop/stale-delivery
races. It does not verify a browser engine.

The separate real-browser suite uses the locked development-only Playwright
dependency. Install it using Node/npm, then run against installed Microsoft Edge:

```powershell
npm ci --prefix verification/PwaChecks --ignore-scripts
node verification/PwaChecks/browser.mjs
```

After installing the locked development dependencies, you can optionally set
`PLAYWRIGHT_MODULE` to the absolute path of another existing Playwright
`index.mjs`, then run the same command. Optionally set `PWA_BROWSER_PATH` to another
installed Chromium browser executable. For the same browser as CI, run
`npx --no-install playwright install chromium` from `verification/PwaChecks`, then
set `PWA_BROWSER_CHANNEL=chromium` in the current process. Linux CI adds `--with-deps`
to install browser OS dependencies. Dependency/browser installation downloads files;
the test script itself does not. It starts a disposable loopback server and temporary asset copy, then checks
real DOM forms, language switching with unsaved inputs and pending reminders,
midnight logging, timer state, raw/stored HTML injection, a 390-pixel
viewport, migration from the v1 worker, online app-only updates, offline language switching
and restricted server routes. It cleans up the browser, server and temporary copy.
The notification checks use a real active worker registration with injected API
responses, including a constructor that throws as on mobile. They verify inline
fallback, permission failure and pending Stop without emitting an OS notification.
OS/mobile notification delivery, suspended mobile tabs,
installation prompts, screen-reader use and other engines still need device checks.

## Usability and accessibility

The PWA provides a keyboard skip link, visible focus outlines, an ARIA progress bar,
action/storage status regions and associated inline errors. An invalid manual range
keeps the saved plan and focuses the marked field. Layout checks include 320 CSS
and 280 pixels with text enlarged to 200%; reduced-motion preference disables transitions.
The browser suite also runs an automated axe scan for its configured WCAG A/AA
rules. The scan covers the tested page states, not every browser or assistive tool.

Android fields have persistent associated labels, controls can grow with font size,
and the summary cards stack on narrow displays or with enlarged fonts. The next
reminder spans the available width, and navigation uses two rows when large text
needs more room on a narrow phone. The detailed history
screen offers expandable text values for both canvas charts; the decorative charts
and mini-bar glyphs are excluded from accessibility navigation. Reminder list edit
and delete buttons include the reminder title. A system-settings shortcut helps
recover blocked notification channels. These changes are compiled and checked in
resources. Local Android 15 emulator checks also exercised the four destinations,
keyboard space, recreation and 320 dp width with 200% font scaling. Full focus
traversal and TalkBack speech still need manual acceptance. See the
[manual QA steps](DrinkWater.Android/README.md#pristupnost-a-rucne-overenie).

No WCAG certification, Android device acceptance, release readiness or hosted CI
success is implied. Known limits remain: approximate notifications, no cross-app
sync, the PWA's single-day/single-tab storage, and unencrypted manual exports.
