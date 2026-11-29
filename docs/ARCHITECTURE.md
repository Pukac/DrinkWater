# Current architecture

These diagrams describe the working tree after the staged fixes. Android and the
browser prototype are separate applications: they do not share code, storage,
notification permissions or a synchronization service. No custom backend or account
system is implemented. CI configuration is present; a hosted CI run has not yet
been verified. The diagrams show implemented responsibilities, not a proposed rewrite.

## Components and data boundaries

```mermaid
flowchart TB
    User[User]
    subgraph AndroidApp[Native Android application]
        Main[MainActivity - Today / History / Profile / More]
        Guide[GuideActivity - offline usage guide]
        Views[InsightsActivity and CustomRemindersActivity]
        Domain[AppState and HydrationCalculator]
        Plans[DaytimeReminderPlan / EveningReminderPlan / CustomReminderPlan]
        Work[AppWork - serial background queue]
        Store[AppStateStore / AppStateStorage / CustomReminderStore]
        Recovery[StorageRecovery - explicit recovery and retry]
        Prefs[(Private SharedPreferences)]
        Scheduler[ReminderScheduler / CustomReminderScheduler]
        Receivers[ReminderReceiver / CustomReminderReceiver / RestoreRemindersReceiver]
        Backup[BackupActivity / BackupFile / WaterBackup]
        Main --> Domain
        Main --> Guide
        Main --> Work
        Main --> Recovery
        Views --> Store
        Views --> Recovery
        Views --> Domain
        Views --> Work
        Store <--> Prefs
        Scheduler --> Plans
        Scheduler <--> Prefs
        Receivers --> Work
        Receivers <--> Prefs
        Backup --> Work
        Work --> Store
        Work --> Scheduler
        Recovery --> Backup
    end
    subgraph AndroidOS[Android system boundary]
        Alarm[AlarmManager - inexact alarms]
        Notification[NotificationManager and permissions]
        Events[Boot / package update / clock and zone changes]
        Picker[Storage Access Framework]
    end
    User --> Main
    User --> Views
    User --> Backup
    Scheduler --> Alarm
    Alarm --> Receivers
    Events --> Receivers
    Receivers --> Notification
    Notification --> User
    Backup <--> Picker
    Picker <--> Files[User-selected unencrypted exports]
    Prefs -. excluded by manifest and XML rules .-> SystemBackup[System cloud backup and device transfer]

    subgraph Browser[Separate PWA - browser boundary]
        UI[index.html / styles.css / app.js]
        Local[(localStorage - one day and settings)]
        Timers[Page-session timers]
        SW[sw.js - network first for public assets]
        Cache[(Cache Storage - public shell and icon)]
        UI <--> Local
        UI --> Timers
        UI --> SW
        SW <--> Cache
    end
    User --> UI
    Timers --> BrowserNotice[Worker / desktop notification and in-page status]
    SW --> Host[HTTP localhost or HTTPS host]
```

The Android profile, history, custom notes and runtime scheduling metadata currently
share one preferences file. System backup/transfer excludes the entire app data
domains. The portable JSON backup permits only history, manual settings and custom
reminders; it excludes questionnaire fields and alarm tokens. User-written notes
can still be sensitive. A chosen file provider can synchronize exports to a cloud
independently of the system backup opt-out.

`AppWork` orders Android state writes and alarm application from activities and
receivers on a background queue. Document-provider I/O runs separately, so a slow
provider does not occupy the state queue. `AppStateStore` reloads, validates,
changes and commits state under a process-wide
lock shared by screens, water receivers and restore. No caller saves a detached
screen snapshot. Only an absent state key means first run; malformed or inconsistent
stored data raises an error without writing defaults. Main/Insights show a recovery
screen with an explicit retry. Receivers stop the affected water operation. The
separate `DrinkWaterRecovery` export preserves the original state/reminder strings,
including questionnaire data, and is not accepted by the portable backup importer.
It is unencrypted and can require manual salvage. No multi-process writer is
configured, and no transaction spans preferences, AlarmManager and file providers.

The native app stores its English/Slovak preference separately from the hydration
state and portable backup. Activities and notification receivers use a localized
Android context. The shared .NET model formats its explanations using the same
culture. The PWA stores its selection under `drinkwater-ritual-language` and
caches both manifests for offline use.

Recommendation presentation has its own version in `AppState`. Version 2 renders
the saved estimate using the submitted answers, original age rule and stored
result numbers. Version 1 stored the age rule in its Slovak breakdown and safety
text. The reader recognizes that format so a manual plan edit or a subsequent
birthday cannot change the earlier estimate when its language changes. Unsupported
versions still discard the derived cache. Migration happens in memory until the
next normal state update. Recovery export preserves the original strings.
When changing persisted recommendation wording/policy again, bump
`CurrentRecommendationTextVersion`; it is separate from the portable backup version.

Code: [state and domain transitions](../DrinkWater.Android/AppState.cs),
[local storage](../DrinkWater.Android/AppStateStorage.cs),
[serialized state operations and validation](../DrinkWater.Android/AppStateStore.cs),
[recovery screen](../DrinkWater.Android/StorageRecovery.cs),
[water scheduling and recovery receiver](../DrinkWater.Android/ReminderScheduler.cs),
[custom scheduling](../DrinkWater.Android/CustomReminderScheduler.cs),
[time-zone resolution](../DrinkWater.Android/ReminderTime.cs),
[backup schema](../DrinkWater.Android/WaterBackup.cs),
[manifest](../DrinkWater.Android/AndroidManifest.xml),
[backup exclusions](../DrinkWater.Android/Resources/xml/data_extraction_rules.xml).

The native [main layout](../DrinkWater.Android/Resources/layout/activity_main.xml)
contains four separate scrollable destinations inside a content frame and a fixed
bottom navigation bar. `MainActivity` switches their visibility; only Today contains
the current totals and quick logging. History owns summaries and the detailed
`InsightsActivity` entry, Profile owns the optional questionnaire/results, and More
owns the goal, reminder settings and backup/custom-reminder entry points. Switching
destinations renders the current in-memory state without writing or touching alarms.
A date change triggers a read-only refresh of that snapshot.
History statistics are computed on demand in the background. The selected
destination and form baselines are retained in Android instance state. The
active screen receives state committed by the water reminder receiver. A resume
refresh only updates fields without unsaved edits. The custom reminder editor saves a
small draft in instance state and reopens it after recreation. This is view navigation within
the existing activity, with no new storage layer or cross-app synchronization.

The next-reminder status spans the full card width. Summary cards stack for narrow
screens/larger text, and the navigation adapts to two rows with large text on narrow
phones. [ScreenInsets](../DrinkWater.Android/ScreenInsets.cs) reserves Android 15+
system-bar/cutout and keyboard space; older Android versions use the platform fit.
This follows [Android's edge-to-edge inset guidance](https://developer.android.com/develop/ui/views/layout/edge-to-edge).

## Android reminder and quick logging

```mermaid
sequenceDiagram
    actor User
    participant Main as MainActivity
    participant State as AppState / storage
    participant Plan as ReminderScheduler
    participant OS as Android alarm and notification services
    participant Receiver as ReminderReceiver
    User->>Main: Save reminder mode
    Main->>State: Serialized update - reload and validate latest state
    alt Stored state invalid or inaccessible
        State-->>Main: Error without default replacement
        Main-->>User: Recovery screen and explicit retry
    else Valid state
        Main->>State: Reset local day and apply requested settings
        Main->>Plan: Compute desired schedule
        Main->>State: Commit state and desired schedule
        alt Off or notifications blocked
            Plan->>OS: Cancel alarm and visible water notification
        else Enabled
            Plan->>OS: Schedule one inexact alarm
        end
    end
    Note over Main,Plan: Resume preserves a valid pending daytime term. Logging or plan edits recalculate it.
    OS->>Receiver: Reminder broadcast, possibly delayed
    Receiver->>State: Load latest state and synchronize local day
    Receiver->>Receiver: Check due time, daily window, goal and permission
    Receiver->>Plan: Advance delivered term
    Receiver->>State: Save next term
    Receiver->>OS: Apply committed term
    alt Reminder eligible
        Receiver->>State: Store one-use action token
        Receiver->>OS: Show notification with logging action
        User->>OS: Log 250 ml
        OS->>Receiver: Drink action with token
        alt Current token
            Receiver->>State: Reload valid state, check token, add dose and timestamp
            Receiver->>Plan: Recalculate after logging
            Receiver->>State: Commit dose and token removal together
            Receiver->>OS: Apply committed term
            Receiver->>OS: Dismiss notification
        else Missing or replaced token
            Receiver->>Receiver: Ignore action
        end
    end
```

[ReminderReceiver](../DrinkWater.Android/ReminderReceiver.cs) implements this water
flow. Custom reminders use a generation token and a persisted map of due UTC
instants; they display their title/note and never record water. Invalid timestamp
ranges in the runtime cache are recomputed from the stored reminders. Calendar candidates
resolve missing spring times forward and ambiguous autumn times to the later
instant. Receivers restore schedules after system events. These paths are wired
in code and the merged manifest; actual OS delivery, reboot and OEM behavior still
require device checks.

## Manual backup and restore

```mermaid
sequenceDiagram
    actor User
    participant UI as BackupActivity
    participant File as System file picker / selected file
    participant Model as BackupFile / WaterBackup
    participant Store as AppStateStore
    participant Prefs as SharedPreferences
    participant Plan as Android schedulers
    User->>UI: Select JSON backup
    UI->>File: Open document
    File-->>Model: Stream, at most 4 MiB
    Model->>Model: Validate version, fields and history
    alt Invalid, oversized or unreadable
        Model-->>UI: Error, no replacement
    else Valid
        UI->>User: Show summary and warn if local state is damaged
        alt Cancel
            User-->>UI: Keep current data
        else Confirm
            User-->>UI: Restore
            UI->>Store: Restore with explicit replacement choice
            Store->>Model: Prepare independent state and reminder copies
            Note over Model: Keep valid local questionnaire, confirmed damaged state uses defaults
            Note over Store: Do not parse damaged old reminders, restored reminders are disabled
            Store->>Prefs: Commit both lists and remove old runtime keys together
            UI->>Plan: Cancel old alarms and notifications
            UI-->>User: Restore complete, reminders off
        end
    end
```

[BackupFile](../DrinkWater.Android/BackupFile.cs) applies the same 4 MiB UTF-8 budget
to JSON import/export. A portable backup requires explicit format, version and
history fields. Version 2 also requires the custom reminder list.
After the picker creates an export destination, the app completes the write
across activity recreation.
[PrepareRestore](../DrinkWater.Android/WaterBackup.cs) is
tested independently of Android. The commit, picker and OS cancellation are Android
integration boundaries; a model test does not demonstrate successful device I/O.
Preferences and AlarmManager do not share a transaction: an error after the commit
can leave new data stored while OS cancellation reports failure. Restored reminder
flags remain off and old action keys are removed; the UI reports the failure.
Version 1 backups clear the custom reminder list because that format has none.
Restore no longer depends on parsing the old custom reminder collection. Cancellation
of app notifications uses `CancelAll` after replacement. The old strings remain
untouched until a confirmed restore; a recovery copy can be exported beforehand.

## PWA session and offline behavior

[app.js](../app.js) owns a local-day counter and in-memory timer generation/map.
No timer IDs or active-session flag are resumed from storage. Saving an active
plan replaces timers; Stop cancels them. Date/offset reconciliation runs before
logging, periodically and on focus/pageshow/visibility changes. Suspended callbacks
over five minutes old or from an obsolete day/offset are dropped.

Eligible reminders update the next-time label and in-page live status before any
await. With granted permission, `app.js` gets an already active registration and
calls `showNotification`; it does not wait on `serviceWorker.ready` for delivery.
The guarded desktop constructor is the next fallback. API failure or unavailable
permission leaves a non-modal status message near quick logging. Generation,
date/offset, permission and freshness are rechecked before a delayed OS submission.
Already submitted browser/OS notifications cannot be recalled by Stop.

[sw.js](../sw.js) preloads only public shell assets and the icon. It fetches fresh
assets online, updates the scoped cache and falls back offline. Activation removes
older caches for this scope and the original v1 cache. There is no push server or
service-worker notification scheduler. [The loopback server](../verification/PwaChecks/serve.mjs)
exposes an allowlist of public assets, not the repository directory.

## Verification and practical limits

- Linked production models run in the .NET console checks without an Android device.
- The production state store runs with in-memory preferences for concurrent writes,
  invalid data, combined dose/token commits and recovery. This does not emulate
  Android disk durability or demonstrate recovery UI/file-provider behavior.
- Node VM checks use a synthetic clock/DOM/storage. Edge/Chromium checks use actual
  DOM, service workers, offline behavior, keyboard navigation and an automated axe
  scan. An axe pass is not a WCAG conformance or screen-reader certification.
- Notification regression checks inject an unsupported mobile constructor and
  worker/permission failures into a real browser registration; they do not prove
  OS notification delivery on a physical Android/iOS browser.
- Android resource checks protect field labels and scalable controls; TalkBack,
  large font rendering and actual notification interactions remain device checks.
- [Verify CI](../.github/workflows/verify.yml) defines builds/checks only. It does not
  publish a site, upload a release or install an APK on a device.

For commands and version pins, see the [README](../README.md). For user journeys,
see the [Android guide](../DrinkWater.Android/README.md) and the README's PWA section.
