using System.Text.Json;
using System.Globalization;
using DrinkWater.Android;

CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
var day = new DateTime(2026, 10, 12);
var checks = 0;
LocalizationChecks.Run(Check);
void Check(bool condition, string label)
{
    if (!condition) throw new Exception(label);
    checks++;
}
void Reject(Action action, string label)
{
    var rejected = false;
    try { action(); } catch (InvalidDataException) { rejected = true; }
    Check(rejected, label);
}
string Snapshot<T>(T value) => JsonSerializer.Serialize(value);
DailyHydrationRecord Record(AppState state, DateTime date) =>
    state.History.Single(item => item.Date == date.ToString("yyyy-MM-dd"));
AppState LoggedDay()
{
    var state = AppState.CreateDefault(day.AddHours(18));
    state.AddConsumed(500, day.AddHours(18));
    return state;
}
WaterBackup RoundTrip(AppState state, string label)
{
    var restored = JsonSerializer.Deserialize<WaterBackup>(Snapshot(WaterBackup.From(state)))!;
    restored.Validate();
    Check(Snapshot(restored.History) == Snapshot(state.History), label);
    return restored;
}

// A still-open screen can synchronize without taking the usual ResetForToday path.
var rollover = LoggedDay();
var yesterdayBefore = Snapshot(Record(rollover, day));
rollover.SyncTodayRecord(localNow: day.AddDays(1).AddMinutes(1));
Check(rollover.LastTrackedDate == "2026-10-13" && rollover.ConsumedMl == 0,
    "Direct sync after local midnight activates an empty new day");
Check(Record(rollover, day.AddDays(1)).ConsumedMl == 0 && Record(rollover, day.AddDays(1)).Events.Count == 0,
    "Direct sync does not copy yesterday's intake into today");
Check(Snapshot(Record(rollover, day)) == yesterdayBefore, "Midnight sync preserves yesterday's total, goal and events");
RoundTrip(rollover, "Backup roundtrip after direct midnight sync preserves history");

var midnightDrink = LoggedDay();
midnightDrink.AddConsumed(250, day.AddDays(1).AddMinutes(2));
Check(midnightDrink.ConsumedMl == 250 && Record(midnightDrink, day.AddDays(1)).ConsumedMl == 250,
    "First drink after midnight belongs only to the new day");
Check(Record(midnightDrink, day.AddDays(1)).Events is [{ Time: "00:02", AmountMl: 250 }],
    "Drink timestamp uses the same supplied local clock as its date");
Check(Snapshot(Record(midnightDrink, day)) == yesterdayBefore, "Midnight drink preserves previous day's data");

// Returning to an existing calendar day must load its data, not overwrite it.
var travelling = LoggedDay();
travelling.AddConsumed(250, day.AddDays(1).AddHours(7));
travelling.ApplyManualPlan(new ManualPlan(2800, 8, "08:00", "20:00"), day.AddDays(1).AddHours(7));
travelling.ResetForToday(localNow: day.AddHours(20));
Check(travelling.ConsumedMl == 500 && Record(travelling, day).Events.Count == 1,
    "Moving the local date backward restores its existing intake");
Check(Record(travelling, day).GoalMl == 2200 && Record(travelling, day.AddDays(1)).GoalMl == 2800,
    "Backward sync preserves the goal originally recorded for each day");
travelling.AddConsumed(150, day.AddHours(20));
Check(Record(travelling, day).ConsumedMl == 650 && Record(travelling, day).Events.Count == 2,
    "Logging on a revisited date adds to its existing intake");
Check(Record(travelling, day).GoalMl == 2200, "Logging on a revisited date preserves its historical goal");
RoundTrip(travelling, "Backup accepts history later than the currently active local date");
travelling.ResetForToday(localNow: day.AddDays(1).AddHours(8));
Check(travelling.ConsumedMl == 250 && Record(travelling, day.AddDays(1)).Events.Count == 1,
    "Moving forward again restores the other day's intake");
Check(Record(travelling, day).GoalMl == 2200 && Record(travelling, day.AddDays(1)).GoalMl == 2800,
    "Forward sync preserves both historical goals");
travelling.AddConsumed(330, day.AddDays(1).AddHours(8));
travelling.ResetForToday(localNow: day.AddDays(2));
travelling.ResetForToday(localNow: day.AddHours(22));
Check(travelling.ConsumedMl == 650 && Record(travelling, day.AddDays(1)).ConsumedMl == 580,
    "Repeated forward and backward date changes preserve every logged dose");
Check(Record(travelling, day.AddDays(1)).Events.Select(e => e.AmountMl).SequenceEqual([250, 330]),
    "Returning to an earlier day does not alter later event details");
RoundTrip(travelling, "Backup roundtrip after repeated date changes preserves history");

var beforeRepeatedSync = Snapshot(travelling);
travelling.SyncTodayRecord(localNow: day.AddHours(22));
travelling.SyncTodayRecord(localNow: day.AddHours(23));
Check(Snapshot(travelling) == beforeRepeatedSync, "Repeated same-day sync is idempotent");
var otherDays = Snapshot(travelling.History.Where(item => item.Date != "2026-10-12").ToList());
travelling.ResetForToday(forceReset: true, localNow: day.AddHours(23));
Check(travelling.ConsumedMl == 0 && Record(travelling, day).ConsumedMl == 0 && Record(travelling, day).Events.Count == 0,
    "Explicit reset clears the active day's total and events together");
Check(Snapshot(travelling.History.Where(item => item.Date != "2026-10-12").ToList()) == otherDays,
    "Explicit reset preserves all other days");
Check(Record(travelling, day).GoalMl == 2200, "Explicit intake reset preserves the day's goal");
RoundTrip(travelling, "Backup remains valid after explicitly resetting a revisited day");

var resetNewDay = LoggedDay();
resetNewDay.ResetForToday(forceReset: true, localNow: day.AddDays(1));
Check(resetNewDay.LastTrackedDate == "2026-10-13" && resetNewDay.ConsumedMl == 0 &&
    Record(resetNewDay, day.AddDays(1)).ConsumedMl == 0 && Record(resetNewDay, day.AddDays(1)).Events.Count == 0,
    "Explicit reset creates an empty active day when no record exists yet");
Check(Snapshot(Record(resetNewDay, day)) == yesterdayBefore,
    "Explicit reset on a previously nonexistent day preserves yesterday");

// Retention must leave the writable active day present even when the clock moves far back.
var retained = LoggedDay();
for (var offset = 1; offset <= 120; offset++)
{
    retained.History.Add(new DailyHydrationRecord
    {
        Date = day.AddDays(offset).ToString("yyyy-MM-dd"),
        GoalMl = 2200,
        ConsumedMl = offset,
        Events = []
    });
}
retained.SyncTodayRecord(localNow: day.AddHours(19));
Check(retained.History.Count == 120, "History retention remains bounded to 120 days");
Check(Snapshot(Record(retained, day)) == yesterdayBefore, "Retention keeps an active date older than all other records");
retained.AddConsumed(150, day.AddHours(19));
Check(Record(retained, day).ConsumedMl == 650 && Record(retained, day).Events.Count == 2,
    "The retained active date remains writable without losing its first dose");
RoundTrip(retained, "Backup roundtrip accepts retained records beyond the active local date");

var manual = LoggedDay();
manual.AddConsumed(250, day.AddDays(1).AddHours(10));
var previousManualDay = Snapshot(Record(manual, day));
var todayEvents = Snapshot(Record(manual, day.AddDays(1)).Events);
manual.NextReminderUtc = 123456789;
manual.ApplyManualPlan(new ManualPlan(3000, 3, "09:00", "21:00"), day.AddDays(1).AddHours(10));
Check(manual.NextReminderUtc == 0, "An explicit manual plan edit discards the old alarm before rescheduling");
Check(manual.GoalMl == 3000 && manual.RemindersPerDay == 3 && manual.StartTime == "09:00" && manual.EndTime == "21:00",
    "Valid manual edit applies all four settings together");
Check(manual.Schedule.SequenceEqual(["09:00", "15:00", "21:00"]), "Valid manual edit rebuilds the schedule");
Check(manual.ConsumedMl == 250 && Record(manual, day.AddDays(1)).ConsumedMl == 250 &&
    Snapshot(Record(manual, day.AddDays(1)).Events) == todayEvents,
    "Editing a manual plan preserves today's intake and events");
Check(Record(manual, day.AddDays(1)).GoalMl == 3000 && Snapshot(Record(manual, day)) == previousManualDay,
    "Editing a manual plan changes only the active day's historical goal");
RoundTrip(manual, "Backup roundtrip after a valid manual edit preserves history");

var midnightManual = LoggedDay();
midnightManual.ApplyManualPlan(new ManualPlan(3000, 3, "09:00", "21:00"), day.AddDays(1).AddMinutes(1));
Check(midnightManual.LastTrackedDate == "2026-10-13" && midnightManual.ConsumedMl == 0 &&
    Record(midnightManual, day.AddDays(1)).ConsumedMl == 0 && Record(midnightManual, day.AddDays(1)).Events.Count == 0,
    "First action after midnight can edit the plan without copying yesterday's intake");
Check(Record(midnightManual, day.AddDays(1)).GoalMl == 3000 && Snapshot(Record(midnightManual, day)) == yesterdayBefore,
    "Manual edit after midnight sets today's goal and preserves all of yesterday's data");
RoundTrip(midnightManual, "Backup stays valid when a manual edit is the first action after midnight");

var invalidPlans = new (ManualPlan Plan, string Label)[]
{
    (new(3000, 3, "20:00", "08:00"), "reversed range"),
    (new(3000, 3, "08:00", "08:00"), "equal endpoints"),
    (new(3000, 3, "8:00", "20:00"), "missing leading hour digit"),
    (new(3000, 3, "08:0", "20:00"), "missing minute digit"),
    (new(3000, 3, "08:00:00", "20:00"), "seconds in start time"),
    (new(3000, 3, "08:00", "20:00:00"), "seconds in end time"),
    (new(3000, 3, "24:00", "20:00"), "hour outside clock"),
    (new(3000, 3, "08:60", "20:00"), "minute outside clock"),
    (new(3000, 3, "wrong", "20:00"), "non-time text"),
    (new(3000, 3, "08:00", ""), "empty end time"),
    (new(3000, 3, " 08:00", "20:00"), "whitespace in start time"),
    (new(3000, 3, null!, "20:00"), "null start time"),
    (new(499, 3, "08:00", "20:00"), "goal below minimum"),
    (new(5001, 3, "08:00", "20:00"), "goal above maximum"),
    (new(3000, 0, "08:00", "20:00"), "reminder count below minimum"),
    (new(3000, 17, "08:00", "20:00"), "reminder count above maximum")
};
foreach (var (plan, label) in invalidPlans)
{
    var unchanged = LoggedDay();
    unchanged.ActiveReminderSchedule = ["19:00"];
    unchanged.ActiveReminderSummary = "Existing plan";
    var before = Snapshot(unchanged);
    Reject(() => unchanged.ApplyManualPlan(plan, day.AddDays(1)), "Reject invalid manual plan: " + label);
    Check(Snapshot(unchanged) == before, "Rejected plan cannot mutate any state, including midnight rollover: " + label);

    var invalidBackup = WaterBackup.From(LoggedDay());
    invalidBackup.GoalMl = plan.GoalMl;
    invalidBackup.RemindersPerDay = plan.RemindersPerDay;
    invalidBackup.StartTime = plan.StartTime;
    invalidBackup.EndTime = plan.EndTime;
    Reject(invalidBackup.Validate, "Backup enforces the same manual plan contract: " + label);
}
foreach (var plan in new[] { new ManualPlan(500, 1, "00:00", "00:01"), new ManualPlan(5000, 16, "00:00", "23:59") })
{
    var boundary = LoggedDay();
    boundary.ApplyManualPlan(plan, day.AddHours(19));
    Check(boundary.GoalMl == plan.GoalMl && boundary.RemindersPerDay == plan.RemindersPerDay,
        "Inclusive manual plan numeric and clock boundaries are accepted");
    RoundTrip(boundary, "Boundary manual plan produces a valid backup");
}

// Backup dates are local calendar labels, not proof of when the host clock was correct.
var farFuture = AppState.CreateDefault(new DateTime(2099, 1, 1));
farFuture.AddConsumed(330, new DateTime(2099, 1, 1, 10, 15, 0));
farFuture.SyncTodayRecord(localNow: day);
var futureBackup = RoundTrip(farFuture, "Backup accepts a valid distant future date after a clock correction");
Check(futureBackup.History.Any(item => item.Date == "2099-01-01" && item.ConsumedMl == 330),
    "Clock correction does not delete future-labelled records from a backup");

var version1 = JsonSerializer.Deserialize<WaterBackup>("""
    {"Format":"DrinkWater","Version":1,"GoalMl":2200,"RemindersPerDay":8,
     "StartTime":"08:00","EndTime":"20:00",
     "History":[{"Date":"2026-10-12","ConsumedMl":500,"GoalMl":2200,"Events":[]}]}
    """)!;
version1.Validate();
Check(version1.CustomReminders.Count == 0 && version1.EveningReminderTime == "20:00",
    "Version 1 backup without new fields remains compatible");
Check(version1.History[0].ConsumedMl == 500 && version1.History[0].Events.Count == 0,
    "Legacy daily totals without timed events remain valid");

var version2 = WaterBackup.From(LoggedDay());
version2.CustomReminders = [new CustomReminder
{
    Id = "0123456789abcdef0123456789abcdef",
    Title = "Synthetic reminder",
    Note = "Synthetic note",
    Times = ["08:00", "20:00"],
    Days = [DayOfWeek.Monday, DayOfWeek.Friday]
}];
var restoredV2 = JsonSerializer.Deserialize<WaterBackup>(Snapshot(version2))!;
restoredV2.Validate();
Check(restoredV2.Version == 2 && Snapshot(restoredV2.CustomReminders) == Snapshot(version2.CustomReminders),
    "Version 2 JSON roundtrip preserves custom reminder content and schedule");

var duplicateDate = WaterBackup.From(LoggedDay());
duplicateDate.History.Add(new DailyHydrationRecord { Date = "2026-10-12", GoalMl = 2200 });
Reject(duplicateDate.Validate, "Backup rejects duplicate local dates");
foreach (var invalidDate in new[] { "2026-02-30", "2026-2-01", "not-a-date" })
{
    var invalid = WaterBackup.From(LoggedDay());
    invalid.History[0].Date = invalidDate;
    Reject(invalid.Validate, "Backup rejects invalid or noncanonical date: " + invalidDate);
}
var excessEvents = WaterBackup.From(LoggedDay());
excessEvents.History[0].Events.Add(new HydrationEvent { Time = "19:00", AmountMl = 1 });
Reject(excessEvents.Validate, "Backup rejects event sum greater than the recorded daily total");
var partialEvents = WaterBackup.From(LoggedDay());
partialEvents.History[0].ConsumedMl = 750;
partialEvents.Validate();
Check(partialEvents.History[0].Events.Sum(item => item.AmountMl) == 500,
    "Backup accepts older untimed intake together with newer timed events");

// All combinations of the three medical flags must bypass automatic plan changes,
// including goals below the estimate's minimum and above the former 2500 ml cap.
string PlanSnapshot(AppState state) => Snapshot(new {
    state.GoalMl, state.RemindersPerDay, state.StartTime, state.EndTime,
    state.Schedule, state.History, state.ConsumedMl, state.LastTrackedDate,
    state.RemindersEnabled, state.EveningReminder, state.EveningReminderTime,
    state.NextReminderUtc, state.ActiveReminderSchedule, state.ActiveReminderSummary
});
for (var flags = 1; flags < 8; flags++)
foreach (var goal in new[] { 500, 1000, 2500, 5000 })
{
    var restricted = LoggedDay();
    restricted.ApplyManualPlan(new ManualPlan(goal, 3, "09:00", "21:00"), day.AddHours(19));
    restricted.HasFluidRestriction = (flags & 1) != 0;
    restricted.HasKidneyCondition = (flags & 2) != 0;
    restricted.HasHeartCondition = (flags & 4) != 0;
    restricted.RemindersEnabled = true;
    restricted.ActiveReminderSchedule = ["20:00"];
    restricted.ActiveReminderSummary = "Existing reminder";
    restricted.NextReminderUtc = 123456789;
    // Adversarial questionnaire inputs must not influence a restricted goal.
    restricted.WeightKg = 250;
    restricted.WorkoutMinutes = 300;
    restricted.Climate = "hot";
    restricted.CoffeeCups = 12;
    restricted.AlcoholServings = 12;
    restricted.IsPregnantOrBreastfeeding = true;
    restricted.RecommendedGoalMl = 4500; // A stale earlier estimate must not survive.
    var before = PlanSnapshot(restricted);
    var preview = HydrationCalculator.Generate(restricted);
    Check(!preview.PlanCalculated && preview.GoalMl == goal && preview.RemindersPerDay == 3,
        $"Medical flags {flags} retain goal {goal} and frequency in calculator result");
    Check(PlanSnapshot(restricted) == before, "Generating a restricted result does not mutate the plan");
    var result = restricted.UpdateRecommendation(day.AddHours(19));
    Check(!result.PlanCalculated && PlanSnapshot(restricted) == before,
        "Production recommendation action preserves plan, intake and historical goals");
    Check(restricted.RecommendedGoalMl == goal && restricted.RecommendedRemindersPerDay == 3,
        "Displayed values reflect the retained settings rather than a stale estimate");
    var text = restricted.GetRecommendationText();
    Check(text.Notes.Contains("No automatic estimate") && text.SafetyMessage.Contains("does not set a goal") &&
        text.Breakdown.Contains("not a new calculation"),
        "Restricted result explains that the retained goal is not newly calculated");
    var loaded = JsonSerializer.Deserialize<AppState>(Snapshot(restricted))!;
    loaded.UpdateRecommendation(day.AddHours(20));
    Check(PlanSnapshot(loaded) == before && loaded.GoalMl == goal,
        "Repeated calculation after persistence retains the restricted manual plan");
    RoundTrip(loaded, "Restricted recommendation remains compatible with JSON backups");
}

var defaultRestricted = AppState.CreateDefault(day);
defaultRestricted.HasFluidRestriction = true;
defaultRestricted.UpdateRecommendation(day);
Check(defaultRestricted.GoalMl == 2200 && defaultRestricted.GetRecommendationText().SafetyMessage.Contains("default"),
    "A default goal is retained without representing it as a clinician-approved limit");

var unrestricted = LoggedDay();
unrestricted.ApplyManualPlan(new ManualPlan(1000, 3, "09:00", "21:00"), day);
var intakeBeforeEstimate = Snapshot(Record(unrestricted, day).Events);
var estimated = unrestricted.UpdateRecommendation(day);
Check(estimated.PlanCalculated && unrestricted.GoalMl == 2700 && unrestricted.StartTime == "07:30" &&
    unrestricted.EndTime == "20:30", "Unrestricted questionnaire still applies the existing estimate and schedule");
Check(unrestricted.ConsumedMl == 500 && Snapshot(Record(unrestricted, day).Events) == intakeBeforeEstimate,
    "Applying an unrestricted estimate preserves logged intake");
Check(unrestricted.GetRecommendationText().Notes.Contains("not been clinically validated") &&
    unrestricted.GetRecommendationText().SafetyMessage.Contains("does not confirm"),
    "Unrestricted wording does not claim clinical validation or confirm safety");
unrestricted.HasHeartCondition = true;
var estimatedPlan = PlanSnapshot(unrestricted);
unrestricted.UpdateRecommendation(day);
Check(PlanSnapshot(unrestricted) == estimatedPlan && unrestricted.GetRecommendationText().SafetyMessage.Contains("earlier estimate"),
    "Marking a condition retains an earlier estimate without endorsing it");
unrestricted.ApplyManualPlan(new ManualPlan(1000, 3, "09:00", "21:00"), day);
unrestricted.UpdateRecommendation(day);
Check(unrestricted.GoalMl == 1000, "Manual editing remains available after a medical restriction is marked");
unrestricted.HasHeartCondition = false;
Check(unrestricted.UpdateRecommendation(day).PlanCalculated && unrestricted.GoalMl == 2700,
    "Clearing all medical flags allows a new estimate on the next explicit calculation");

// Statistics and age-sensitive estimates must use the same supplied local clock.
var fixedDay = new DateTime(2020, 11, 15);
var fixedStats = AppState.CreateDefault(fixedDay.AddDays(-1));
fixedStats.ApplyManualPlan(new ManualPlan(500, 3, "08:00", "20:00"), fixedDay.AddDays(-1));
fixedStats.AddConsumed(500, fixedDay.AddDays(-1).AddHours(10));
fixedStats.AddConsumed(500, fixedDay.AddHours(10));
fixedStats.History.Add(new DailyHydrationRecord { Date = "2099-01-01", ConsumedMl = 999, GoalMl = 500 });
var stats = fixedStats.CalculateStats(7, fixedDay);
Check(stats.TotalConsumedMl == 1000 && stats.ActiveDays == 2 && stats.GoalHitDays == 2,
    "Statistics use the supplied date window and exclude future-labelled data");
Check(stats.CurrentStreak == 2 && stats.ChartPoints.Last().Label == "11/15" && stats.AveragePerDayMl == 143,
    "Streak, chart and average share the supplied local day");
Check(fixedStats.GenerateInsights(fixedDay).Stats30.CurrentStreak == 2 &&
    fixedStats.GenerateInsights(fixedDay).Stats7.TotalConsumedMl == stats.TotalConsumedMl,
    "Insights propagate the supplied clock to both windows");
var birthdayState = AppState.CreateDefault(fixedDay);
birthdayState.BirthDate = "1965-11-15";
Check(HydrationCalculator.Generate(birthdayState, fixedDay.AddDays(-1)).GoalMl == 2700 &&
    HydrationCalculator.Generate(birthdayState, fixedDay).GoalMl == 2850,
    "The age rule uses the supplied date on both sides of the 55th birthday");
Check(birthdayState.UpdateRecommendation(fixedDay.AddDays(-1)).GoalMl == 2700,
    "Recommendation action propagates the clock into the calculator");

// Privacy policy: explicit opt-out plus exclusions for both Android backup formats.
var privacyDir = Path.Combine(AppContext.BaseDirectory, "Privacy");
var android = (System.Xml.Linq.XNamespace)"http://schemas.android.com/apk/res/android";
void CheckManifest(string path)
{
    var application = System.Xml.Linq.XDocument.Load(path).Root!.Element("application")!;
    Check((string?)application.Attribute(android + "allowBackup") == "false", "System backup is explicitly disabled: " + path);
    Check((string?)application.Attribute(android + "fullBackupContent") == "@xml/backup_rules" &&
        (string?)application.Attribute(android + "dataExtractionRules") == "@xml/data_extraction_rules",
        "Manifest references both supported backup rule formats: " + path);
    Check(application.Attribute(android + "backupAgent") is null, "No custom agent bypasses the file exclusion policy");
}
CheckManifest(Path.Combine(privacyDir, "AndroidManifest.xml"));
if (args.Length == 2 && args[0] == "--manifest") CheckManifest(args[1]);
if (args.Length == 2 && args[0] == "--release-manifest")
{
    // Read the manifest decoded from the final APK, including SDK-injected permissions.
    var manifest = System.Xml.Linq.XDocument.Load(args[1]).Root!;
    var application = manifest.Element("application")!;
    Check(((string?)application.Attribute(android + "debuggable") ?? "false") == "false",
        "Release APK disables Android debugging");
    var permissions = manifest.Elements()
        .Where(e => e.Name.LocalName.StartsWith("uses-permission", StringComparison.Ordinal))
        .Select(e => (string?)e.Attribute(android + "name")).ToHashSet();
    Check(permissions.SetEquals(["android.permission.POST_NOTIFICATIONS", "android.permission.RECEIVE_BOOT_COMPLETED"]),
        "Release APK requests only notification and boot permissions");
}
var legacyRules = System.Xml.Linq.XDocument.Load(Path.Combine(privacyDir, "backup_rules.xml")).Root!;
var modernRules = System.Xml.Linq.XDocument.Load(Path.Combine(privacyDir, "data_extraction_rules.xml")).Root!;
Check(legacyRules.Name == "full-backup-content" && modernRules.Name == "data-extraction-rules", "Backup XML roots match Android formats");
foreach (var rules in new[] { legacyRules, modernRules.Element("cloud-backup")!, modernRules.Element("device-transfer")! })
{
    Check(rules is not null && !rules.Descendants("include").Any(), "Backup mode does not re-include any private content");
    foreach (var domain in new[] { "root", "file", "database", "sharedpref", "external", "device_root", "device_file", "device_database", "device_sharedpref" })
        Check(rules!.Elements("exclude").Any(e => (string?)e.Attribute("domain") == domain && (string?)e.Attribute("path") == "."),
            "Backup mode excludes the entire " + domain + " domain");
}

var privateState = LoggedDay();
privateState.Name = "SYNTHETIC_PRIVATE_NAME";
privateState.BirthDate = "1980-02-03";
privateState.WeightKg = 87;
privateState.HasKidneyCondition = true;
privateState.HasFluidRestriction = true;
privateState.RecommendationNotes = "SYNTHETIC_PRIVATE_NOTES";
privateState.NextReminderUtc = 123456789;
privateState.LastEveningReminderDate = "2026-10-12";
var portable = WaterBackup.From(privateState);
portable.CustomReminders = [new CustomReminder { Title = "User content", Note = "SYNTHETIC_USER_NOTE", Times = ["08:00"], Days = [DayOfWeek.Monday] }];
var exportedText = BackupFile.Serialize(portable);
using (var document = JsonDocument.Parse(exportedText))
{
    var names = document.RootElement.EnumerateObject().Select(p => p.Name).Order().ToArray();
    Check(names.SequenceEqual(new[] { "Format", "Version", "GoalMl", "RemindersPerDay", "StartTime", "EndTime", "EveningReminderTime", "History", "CustomReminders" }.Order()),
        "Portable JSON has an explicit allowlist, without questionnaire or runtime alarm state");
}
Check(!exportedText.Contains(privateState.Name) && !exportedText.Contains(privateState.RecommendationNotes) &&
    exportedText.Contains("SYNTHETIC_USER_NOTE"), "Export omits profile but transparently includes user-written reminder notes");
Check(!portable.ToCsv().Contains("SYNTHETIC"), "CSV contains neither questionnaire nor reminder notes");
byte[] Utf8File(string text) => new System.Text.UTF8Encoding(true).GetPreamble().Concat(System.Text.Encoding.UTF8.GetBytes(text)).ToArray();
var imported = BackupFile.Read(new MemoryStream(Utf8File(exportedText)));
Check(Snapshot(imported.History) == Snapshot(portable.History), "JSON export with BOM is readable by the importer");
var destination = AppState.CreateDefault(day);
destination.Name = "LOCAL_PROFILE";
destination.HasHeartCondition = true;
destination.RemindersEnabled = true;
destination.EveningReminder = true;
destination.LastEveningReminderDate = "2026-10-12";
destination.NextReminderUtc = 123456789;
destination.ActiveReminderSchedule = ["20:00"];
var destinationBefore = Snapshot(destination);
var importBefore = Snapshot(imported);
var prepared = imported.PrepareRestore(destination, day);
Check(Snapshot(destination) == destinationBefore && Snapshot(imported) == importBefore,
    "Preparing or cancelling a restore cannot mutate original state or backup");
Check(prepared.State.Name == "LOCAL_PROFILE" && prepared.State.HasHeartCondition,
    "Manual restore retains the destination's local questionnaire");
Check(!prepared.State.RemindersEnabled && !prepared.State.EveningReminder && prepared.State.NextReminderUtc == 0 &&
    prepared.State.LastEveningReminderDate == "" && prepared.State.ActiveReminderSchedule.Count == 0 &&
    prepared.CustomReminders.All(r => !r.Enabled), "Restore disables reminders and clears ephemeral water scheduling state");
Check(prepared.State.ConsumedMl == 500 && Snapshot(prepared.State.History) == Snapshot(imported.History),
    "Restore replaces history and restores today's total");
prepared.State.History[0].ConsumedMl = 999;
prepared.CustomReminders[0].Note = "Changed copy";
Check(Snapshot(destination) == destinationBefore && Snapshot(imported) == importBefore,
    "Prepared restore collections do not alias live or imported data");
var preparedV1 = version1.PrepareRestore(destination, day);
Check(preparedV1.CustomReminders.Count == 0 && !preparedV1.State.RemindersEnabled,
    "Version 1 restore removes custom reminders and leaves water reminders off");
var invalidRestore = WaterBackup.From(LoggedDay());
invalidRestore.GoalMl = 0;
Reject(() => invalidRestore.PrepareRestore(destination, day), "Invalid restore is rejected before modifying live state");
Check(Snapshot(destination) == destinationBefore, "Failed validation preserves live data");
foreach (var broken in new[] { "", "null", "{broken", exportedText.Replace("\"Version\": 2", "\"Version\": 99") })
{
    var rejected = false;
    try { BackupFile.Read(new MemoryStream(System.Text.Encoding.UTF8.GetBytes(broken))); }
    catch (Exception ex) when (ex is InvalidDataException or JsonException) { rejected = true; }
    Check(rejected, "Empty, malformed or unsupported backup is rejected");
}
var normalBytes = Utf8File(exportedText);
var exactlyLimit = normalBytes.Concat(Enumerable.Repeat((byte)' ', BackupFile.MaxBytes - normalBytes.Length)).ToArray();
Check(BackupFile.Read(new MemoryStream(exactlyLimit)).Version == 2, "Import accepts exactly 4 MiB including BOM");
Reject(() => BackupFile.Read(new MemoryStream(exactlyLimit.Concat(new byte[] { 32 }).ToArray())),
    "Import rejects even one byte beyond the common size limit");
var largeBackup = WaterBackup.From(LoggedDay());
largeBackup.History = Enumerable.Range(0, 80).Select(i => new DailyHydrationRecord {
    Date = day.AddDays(-i).ToString("yyyy-MM-dd"), GoalMl = 2200, ConsumedMl = 1000,
    Events = Enumerable.Range(0, 1000).Select(_ => new HydrationEvent { Time = "08:00", AmountMl = 1 }).ToList()
}).ToList();
largeBackup.Validate();
Reject(() => BackupFile.Serialize(largeBackup), "Export rejects a valid model whose formatted JSON exceeds import capacity");
Check(largeBackup.ToCsv().Length > 0, "CSV export remains available for large histories");

// Static Android resource checks: protect persistent labels and scalable controls.
// These do not exercise TalkBack, native focus handling or visual layout.
foreach (var file in new[] { "activity_main.xml", "activity_insights.xml" })
{
    var layout = System.Xml.Linq.XDocument.Load(Path.Combine(AppContext.BaseDirectory, "Accessibility", file));
    foreach (var control in layout.Descendants().Where(e => e.Name.LocalName is "EditText" or "Spinner"))
    {
        var id = ((string)control.Attribute(android + "id")!).Replace("@+id/", "@id/");
        Check(layout.Descendants("TextView").Any(e => (string?)e.Attribute(android + "labelFor") == id &&
            !string.IsNullOrWhiteSpace((string?)e.Attribute(android + "text"))), "Android field has a persistent associated label: " + id);
    }
    foreach (var control in layout.Descendants().Where(e => e.Name.LocalName is "Button" or "EditText" or "Spinner"))
        Check((string?)control.Attribute(android + "layout_height") == "wrap_content" &&
            (string?)control.Attribute(android + "minHeight") == "48dp", "Android control can grow with text and retains a 48dp target");
}

StorageChecks.Run(Check);
Console.WriteLine($"{checks}/{checks} data checks passed.");
