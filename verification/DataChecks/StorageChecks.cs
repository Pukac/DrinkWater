using System.Text.Json;
using System.Text.Json.Nodes;
using DrinkWater.Android;

internal static class StorageChecks
{
    public static void Run(Action<bool, string> check)
    {
        var now = new DateTime(2026, 11, 15, 10, 0, 0);
        var initial = AppState.CreateDefault(now);
        initial.Name = "SYNTHETIC_LOCAL_PROFILE";
        initial.AddConsumed(500, now);
        string Snapshot<T>(T value) => JsonSerializer.Serialize(value);
        MemoryPreferences Seed(string? json) => new() { Values = {
            [AppStateStore.StateKey] = json,
            [AppStateStore.CustomRemindersKey] = "[]",
            [AppStateStore.DrinkTokenKey] = "synthetic-token"
        } };
        void Reject(Action action, string label)
        {
            try { action(); }
            catch (InvalidDataException) { check(true, label); return; }
            throw new Exception("Expected invalid data: " + label);
        }
        void IoFailure(Action action, string label)
        {
            try { action(); }
            catch (IOException) { check(true, label); return; }
            throw new Exception("Expected I/O error: " + label);
        }

        var empty = new MemoryPreferences();
        var firstRun = new AppStateStore(empty);
        check(firstRun.Load().ConsumedMl == 0 && empty.Commits == 0 && empty.Values.Count == 0,
            "Missing key is first run, and a read does not create data");
        firstRun.Update(state => state.ResetForToday(localNow: now));
        check(empty.Commits == 1 && firstRun.Load().LastTrackedDate == "2026-11-15",
            "The first deliberate update initializes a missing store");

        var prefs = Seed(Snapshot(initial));
        var screen = new AppStateStore(prefs);
        var receiver = new AppStateStore(prefs);
        var staleScreen = screen.Load();
        var readOnlyRollover = screen.Load();
        readOnlyRollover.ResetForToday(localNow: now.AddDays(1));
        check(readOnlyRollover.ConsumedMl == 0 && readOnlyRollover.LastTrackedDate == "2026-11-16" &&
            screen.Load().ConsumedMl == 500 && prefs.Commits == 0,
            "A date rollover for display refreshes the snapshot without persisting tab navigation");
        check(receiver.RecordNotificationDrink("synthetic-token", _ => { }, now)?.ConsumedMl == 750,
            "Notification adds a dose to the latest stored data");
        var updated = screen.Update(state => { state.RemindersEnabled = true; state.NextReminderUtc = 0; });
        check(staleScreen.ConsumedMl == 500 && updated.ConsumedMl == 750 && updated.History.Single().Events.Count == 2,
            "Changing reminder settings from a stale screen preserves the receiver's dose and event");
        screen.Update(state => state.RemindersEnabled = false);
        screen.Update(state => state.ResetForToday(localNow: now));
        check(screen.Load().ConsumedMl == 750 && !screen.Load().RemindersEnabled,
            "Disable and permission/resume refresh preserve the newer recorded total");
        check(receiver.RecordNotificationDrink("synthetic-token", _ => throw new Exception("Duplicate action"), now) is null &&
            screen.Load().ConsumedMl == 750, "A duplicate drink token cannot record another dose");
        screen.Update(state => state.ApplyManualPlan(new ManualPlan(1000, 3, "09:00", "21:00"), now));
        check(screen.Load().ConsumedMl == 750 && screen.Load().GoalMl == 1000,
            "Manual editing applies to fresh data without dropping any drinks");
        screen.Update(state => { state.HasHeartCondition = true; state.UpdateRecommendation(now); });
        check(screen.Load().ConsumedMl == 750 && screen.Load().GoalMl == 1000 && screen.Load().HasHeartCondition,
            "Questionnaire edits apply to fresh data and preserve the newer intake and restricted manual goal");
        var priorDay = Snapshot(screen.Load().History);
        receiver.Update(state => state.AddConsumed(250, now.AddDays(1)));
        screen.Update(state => state.ResetForToday(forceReset: true, localNow: now.AddDays(1)));
        check(screen.Load().ConsumedMl == 0 && Snapshot(screen.Load().History.Take(1)) == priorDay,
            "Confirmed reset clears the current day and retains newer stored history from other days");

        var concurrentPrefs = Seed(Snapshot(initial));
        Parallel.For(0, 32, _ => new AppStateStore(concurrentPrefs).Update(state => state.AddConsumed(1, now)));
        var concurrent = new AppStateStore(concurrentPrefs).Load();
        check(concurrent.ConsumedMl == 532 && concurrent.History.Single().Events.Count == 33 && concurrentPrefs.Commits == 32,
            "Separate store instances serialize competing read/change/commit operations without lost updates");

        var malformed = new List<string?> { null, "", " ", "{broken", "null", "[]", "{}", "{\"History\":null}" };
        foreach (Action<JsonObject> damage in new Action<JsonObject>[] {
            root => root["History"] = null,
            root => root["History"]![0] = null,
            root => root["History"]![0]!["Events"] = null,
            root => root["History"]![0]!["Events"]![0] = null,
            root => root["History"]![0]!["Date"] = "not-a-date",
            root => root["History"]![0]!["Events"]![0]!["Time"] = "25:00",
            root => root["History"]![0]!["ConsumedMl"] = 1,
            root => root["History"]!.AsArray().Add(root["History"]![0]!.DeepClone()),
            root => root["ConsumedMl"] = -1,
            root => { root["ConsumedMl"] = int.MaxValue; root["History"]![0]!["ConsumedMl"] = int.MaxValue; },
            root => root["GoalMl"] = 0,
            root => root["NextReminderUtc"] = long.MaxValue,
            root => root["Schedule"] = null,
            root => root["ActiveReminderSchedule"] = null,
            root => root["Name"] = null,
            root => root["StartTime"] = "21:00",
            root => root["History"] = new JsonArray(Enumerable.Range(0, 121).Select(i => {
                var record = root["History"]![0]!.DeepClone(); record["Date"] = now.AddDays(-i).ToString("yyyy-MM-dd"); return record;
            }).ToArray())
        })
        {
            var node = JsonNode.Parse(Snapshot(initial))!.AsObject(); damage(node); malformed.Add(node.ToJsonString());
        }
        foreach (var json in malformed)
        {
            var damaged = Seed(json);
            var store = new AppStateStore(damaged);
            var before = Snapshot(damaged.Values);
            Reject(() => store.Load(), "Present malformed/invalid state is not treated as first run");
            Reject(() => store.Update(_ => throw new Exception("A mutation ran before validation")),
                "Invalid data blocks mutation and implicit replacement");
            Reject(() => store.RecordNotificationDrink("synthetic-token", _ => { }, now),
                "A drink action cannot consume its token against invalid state");
            check(before == Snapshot(damaged.Values) && damaged.Commits == 0,
                "Failed reads and writes preserve all original preference values, including the action token");
            using var recovery = JsonDocument.Parse(store.ExportRecoveryCopy());
            check(recovery.RootElement.GetProperty("AppStateJson").GetString() == json &&
                recovery.RootElement.GetProperty("HasAppState").GetBoolean() && damaged.Commits == 0,
                "Recovery export preserves original text, including invalid/empty/null data, without a write");
        }

        var importPrefs = Seed(Snapshot(initial));
        var export = WaterBackup.From(initial);
        export.CustomReminders = [new CustomReminder {
            Title = "Synthetic reminder", Times = ["08:00"], Days = [DayOfWeek.Monday]
        }];
        importPrefs.Values[AppStateStore.CustomRemindersKey] = Snapshot(export.CustomReminders);
        var beforeImport = Snapshot(importPrefs.Values);
        foreach (var field in new[] { "Format", "Version", "History", "CustomReminders" })
        {
            var incomplete = JsonNode.Parse(BackupFile.Serialize(export))!.AsObject();
            incomplete.Remove(field);
            using var input = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(incomplete.ToJsonString()));
            Reject(() => new AppStateStore(importPrefs).Restore(BackupFile.Read(input), false, now),
                "Import rejects missing " + field);
            check(importPrefs.Commits == 0 && Snapshot(importPrefs.Values) == beforeImport,
                "Rejecting an incomplete backup preserves history, custom reminders and action token");
        }
        var wrongVersion = JsonNode.Parse(BackupFile.Serialize(export))!.AsObject();
        wrongVersion["Version"] = "2";
        using (var input = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(wrongVersion.ToJsonString())))
            Reject(() => BackupFile.Read(input), "Import rejects a nonnumeric backup version");

        using (var cancellation = new CancellationTokenSource())
        using (var input = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(BackupFile.Serialize(export))))
        {
            cancellation.Cancel();
            var cancelled = false;
            try { BackupFile.Read(input, cancellation.Token); }
            catch (OperationCanceledException) { cancelled = true; }
            check(cancelled && input.Position == 0, "A cancelled backup import leaves the stream unread");
        }

        var failed = Seed(Snapshot(initial));
        var failedStore = new AppStateStore(failed);
        var failedBefore = Snapshot(failed.Values);
        Reject(() => failedStore.Update(_ => throw new InvalidDataException("Synthetic mutation rejection")),
            "A rejected operation does not commit any partial change");
        Reject(() => failedStore.Update(state => state.History = null!), "Invalid mutations are rejected before commit");
        check(failedBefore == Snapshot(failed.Values) && failed.Commits == 0,
            "Rejected mutations leave the stored state unchanged");
        failed.FailWrites = true;
        var applied = 0;
        IoFailure(() => failedStore.Update(state => state.AddConsumed(250, now), _ => applied++),
            "Commit failure is reported to the caller");
        IoFailure(() => failedStore.RecordNotificationDrink("synthetic-token", _ => { }, now, _ => applied++),
            "A failed notification commit is not reported as successful");
        check(applied == 0, "A failed commit cannot apply alarms for either logging entry point");
        var synchronized = Seed(Snapshot(initial));
        var synchronizedStore = new AppStateStore(synchronized);
        var durableMlWhenApplying = 0;
        var tokenGoneWhenApplying = false;
        synchronizedStore.RecordNotificationDrink("synthetic-token", _ => { }, now, _ =>
        {
            durableMlWhenApplying = synchronizedStore.Load().ConsumedMl;
            tokenGoneWhenApplying = !synchronized.Contains(AppStateStore.DrinkTokenKey);
        });
        check(durableMlWhenApplying == 750 && tokenGoneWhenApplying,
            "Notification dose and token consumption are committed before applying the alarm");
        check(failed.Values[AppStateStore.DrinkTokenKey] == "synthetic-token",
            "The commit contract contains both state and token, with no earlier token-only write");

        var backup = WaterBackup.From(initial);
        backup.CustomReminders = [new CustomReminder { Title = "SYNTHETIC_REMINDER", Times = ["08:00"], Days = [DayOfWeek.Monday] }];
        var damagedPrefs = Seed("{broken");
        damagedPrefs.Values[AppStateStore.CustomRemindersKey] = "{also broken";
        foreach (var key in new[] { "custom_reminders_due", "custom_reminder_generation", "custom_reminder_signatures" })
            damagedPrefs.Values[key] = "SYNTHETIC_RUNTIME";
        var damagedStore = new AppStateStore(damagedPrefs);
        var originalDamaged = Snapshot(damagedPrefs.Values);
        var invalidRecovery = WaterBackup.From(initial); invalidRecovery.GoalMl = 0;
        Reject(() => damagedStore.Restore(invalidRecovery, replaceDamagedState: true, now),
            "Even confirmed damaged-state replacement must not write defaults before backup validation");
        check(Snapshot(damagedPrefs.Values) == originalDamaged && damagedPrefs.Commits == 0,
            "An invalid backup preserves the damaged original rather than installing a default state");
        var preview = damagedStore.ExportRecoveryCopy();
        Reject(() => damagedStore.Restore(backup, replaceDamagedState: false, now),
            "Restore cannot silently replace damaged local state without explicit consent");
        check(Snapshot(damagedPrefs.Values) == originalDamaged && damagedPrefs.Commits == 0,
            "Recovery preview and cancelled/unconfirmed replacement preserve damaged state and reminders");
        using (var recovery = JsonDocument.Parse(preview))
            check(recovery.RootElement.GetProperty("CustomRemindersJson").GetString() == "{also broken",
                "Recovery export can also retain an unreadable custom reminder collection");
        Reject(() => BackupFile.Read(new MemoryStream(System.Text.Encoding.UTF8.GetBytes(preview))),
            "Sensitive recovery copies are not accepted as ordinary portable backups");
        var recovered = damagedStore.Restore(backup, replaceDamagedState: true, now);
        check(recovered.ConsumedMl == 500 && recovered.Name == "" && !recovered.RemindersEnabled && !recovered.EveningReminder,
            "Confirmed recovery restores history and uses default profile only when the old state is invalid");
        check(damagedPrefs.Commits == 1 && new[] { AppStateStore.DrinkTokenKey, "custom_reminders_due",
            "custom_reminder_generation", "custom_reminder_signatures" }.All(key => !damagedPrefs.Values.ContainsKey(key)),
            "Recovery commits both collections and clears old runtime keys together");
        check(JsonSerializer.Deserialize<List<CustomReminder>>(damagedPrefs.Values[AppStateStore.CustomRemindersKey]!) is [{ Enabled: false }],
            "Valid backup replaces a damaged old custom reminder collection, with restored reminders off");

        var validState = Seed(Snapshot(initial));
        validState.Values[AppStateStore.CustomRemindersKey] = "{broken";
        var retainedProfile = new AppStateStore(validState).Restore(backup, replaceDamagedState: false, now);
        check(retainedProfile.Name == initial.Name && validState.Commits == 1,
            "Damaged custom reminders do not prevent restore, and a valid local profile remains intact");
        var staleBeforeRestore = new AppStateStore(validState).Load();
        var replacement = WaterBackup.From(initial); replacement.GoalMl = 3000;
        new AppStateStore(validState).Restore(replacement, replaceDamagedState: false, now);
        new AppStateStore(validState).Update(state => state.RemindersEnabled = true);
        check(staleBeforeRestore.GoalMl == 2200 && new AppStateStore(validState).Load().GoalMl == 3000,
            "A screen still open after restore changes only the requested setting, without reverting restored data");
        var invalidBackup = WaterBackup.From(initial); invalidBackup.GoalMl = 0;
        var beforeInvalidBackup = Snapshot(validState.Values);
        Reject(() => new AppStateStore(validState).Restore(invalidBackup, replaceDamagedState: true, now),
            "Explicit replacement still validates the selected backup");
        check(Snapshot(validState.Values) == beforeInvalidBackup, "An invalid backup never replaces local data");

        var unreadable = Seed(Snapshot(initial)); unreadable.FailReads = true;
        IoFailure(() => new AppStateStore(unreadable).Load(), "Read I/O failure is not first run");
        IoFailure(() => new AppStateStore(unreadable).Restore(backup, replaceDamagedState: true, now),
            "Permission to replace malformed data does not swallow storage I/O failures");
        check(unreadable.Commits == 0, "Unavailable storage is never reset or written");

        // A real, large local history remains readable even beyond portable backup limits.
        var large = AppState.CreateDefault(now);
        large.AddConsumed(6000, now);
        large.History.Single().Events = Enumerable.Range(0, 6000).Select(_ => new HydrationEvent { Time = "10:00", AmountMl = 1 }).ToList();
        check(new AppStateStore(Seed(Snapshot(large))).Load().ConsumedMl == 6000,
            "Local validation does not impose the portable backup's 5000-event file policy");

        string WithoutRecommendation(AppState state)
        {
            var node = JsonNode.Parse(Snapshot(state))!.AsObject();
            foreach (var key in new[] { "RecommendationTextVersion", "RecommendedGoalMl", "RecommendedRemindersPerDay",
                "ElementProfile", "RecommendationNotes", "RecommendationBreakdown", "SafetyMessage",
                "AgeAtEstimate", "RemovedOutdatedEstimate" }) node.Remove(key);
            return node.ToJsonString();
        }
        var legacy = AppState.CreateDefault(now);
        legacy.ApplyManualPlan(new ManualPlan(1000, 3, "09:00", "21:00"), now);
        legacy.AddConsumed(500, now);
        legacy.Name = "SYNTHETIC_LEGACY_PROFILE";
        legacy.HasFluidRestriction = true;
        legacy.RemindersEnabled = true;
        legacy.NextReminderUtc = new DateTimeOffset(now, TimeSpan.FromHours(1)).AddMinutes(30).ToUnixTimeMilliseconds();
        legacy.ActiveReminderSchedule = ["10:30"];
        legacy.ActiveReminderSummary = "SYNTHETIC_ACTIVE_PLAN";
        legacy.RecommendedGoalMl = 4500;
        legacy.RecommendedRemindersPerDay = 12;
        legacy.ElementProfile = "SYNTHETIC_OLD_ELEMENTS";
        legacy.RecommendationNotes = "SYNTHETIC_OLD_ESTIMATE";
        legacy.RecommendationBreakdown = "SYNTHETIC_OLD_BREAKDOWN";
        legacy.SafetyMessage = "Mas oznacene zdravotne obmedzenie. Appka preto pouziva opatrny rezim.";
        foreach (int? version in new int?[] { null, 0, AppState.CurrentRecommendationTextVersion + 1 })
        {
            var stored = JsonNode.Parse(Snapshot(legacy))!.AsObject();
            if (version is null) stored.Remove("RecommendationTextVersion"); else stored["RecommendationTextVersion"] = version.Value;
            var legacyPrefs = Seed(stored.ToJsonString());
            var original = Snapshot(legacyPrefs.Values);
            var store = new AppStateStore(legacyPrefs);
            var migrated = store.Load();
            check(WithoutRecommendation(migrated) == WithoutRecommendation(legacy),
                "Reading old/unknown recommendation text preserves goal, history, profile and scheduling metadata");
            check(migrated.RecommendedGoalMl == 0 && migrated.RecommendedRemindersPerDay == 0 && migrated.ElementProfile == "" &&
                !migrated.RecommendationNotes.Contains("SYNTHETIC_OLD") && !migrated.SafetyMessage.Contains("opatrny rezim") &&
                migrated.RecommendationBreakdown == "" && migrated.RecommendationTextVersion == AppState.CurrentRecommendationTextVersion,
                "Old cached numbers and misleading text are discarded before being displayed");
            check(migrated.GetRecommendationText().Notes.Contains("No new estimate") &&
                migrated.GetRecommendationText().SafetyMessage.Contains("not a new recommendation"),
                "Migration explains that the saved goal is not a new recommendation");
            check(Snapshot(legacyPrefs.Values) == original && legacyPrefs.Commits == 0,
                "Read-only presentation migration does not rewrite preferences");
            using (var recovery = JsonDocument.Parse(store.ExportRecoveryCopy()))
                check(recovery.RootElement.GetProperty("AppStateJson").GetString() == stored.ToJsonString(),
                    "Recovery export retains the original, unmodified legacy data");
            var result = store.Update(_ => { });
            check(result.RecommendationTextVersion == AppState.CurrentRecommendationTextVersion && legacyPrefs.Commits == 1 &&
                WithoutRecommendation(result) == WithoutRecommendation(legacy),
                "A subsequent serialized update persists the migrated cache without changing the manual plan");
            check(Snapshot(store.Load()) == Snapshot(result), "Repeated loading does not change an already migrated result");
        }
        var currentEstimate = AppState.CreateDefault(now);
        currentEstimate.UpdateRecommendation(now);
        var currentPrefs = Seed(Snapshot(currentEstimate));
        check(currentEstimate.RecommendationTextVersion == AppState.CurrentRecommendationTextVersion &&
            Snapshot(new AppStateStore(currentPrefs).Load()) == Snapshot(currentEstimate) && currentPrefs.Commits == 0,
            "A newly calculated result carries the current text version and survives loading unchanged");
        var fresh = AppState.CreateDefault(now);
        check(fresh.RecommendedGoalMl == 0 && fresh.RecommendedRemindersPerDay == 0,
            "First run does not present the default manual goal as a calculated recommendation");
        var oldWithoutEstimate = JsonNode.Parse(Snapshot(fresh))!.AsObject();
        oldWithoutEstimate.Remove("RecommendationTextVersion");
        check(new AppStateStore(Seed(oldWithoutEstimate.ToJsonString())).Load().RecommendationNotes == "",
            "Legacy state without any estimate does not claim a result was removed");
    }

    private sealed class MemoryPreferences : IStatePreferences
    {
        public Dictionary<string, string?> Values { get; } = [];
        public int Commits { get; private set; }
        public bool FailReads { get; set; }
        public bool FailWrites { get; set; }
        public bool Contains(string key) { if (FailReads) throw new IOException("Synthetic read failure"); return Values.ContainsKey(key); }
        public string? GetString(string key) { if (FailReads) throw new IOException("Synthetic read failure"); return Values.GetValueOrDefault(key); }
        public void Commit(IReadOnlyDictionary<string, string?> changes)
        {
            if (FailWrites) throw new IOException("Synthetic commit failure");
            foreach (var (key, value) in changes)
            {
                if (value is null) Values.Remove(key);
                else Values[key] = value;
            }
            Commits++;
        }
    }
}
