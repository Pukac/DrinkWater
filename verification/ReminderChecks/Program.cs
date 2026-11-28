using DrinkWater.Android;

DateTime? LocalNext(CustomReminder r, DateTime now, TimeZoneInfo? zone = null)
{
    zone ??= TimeZoneInfo.FindSystemTimeZoneById("Europe/Bratislava");
    return CustomReminderPlan.Next(r, ReminderTime.Resolve(now, zone), zone)?.DateTime;
}
var today = new DateTime(2026, 10, 12);
var checks = 0;
void Check(bool condition, string label)
{
    if (!condition) throw new Exception(label);
    checks++;
}
Check(EveningReminderPlan.Next(today.AddHours(18), "20:00", false, "") == today.AddHours(20), "Before evening");
Check(EveningReminderPlan.Next(today.AddHours(21), "20:00", false, "") == today.AddDays(1).AddHours(20), "After evening");
Check(EveningReminderPlan.Next(today.AddHours(20), "20:00", false, "") == today.AddDays(1).AddHours(20), "At evening boundary");
Check(EveningReminderPlan.Next(today.AddHours(18), "20:00", true, "") == today.AddDays(1).AddHours(20), "Goal reached");
Check(EveningReminderPlan.Next(today.AddHours(18), "20:00", false, "2026-10-12") == today.AddDays(1).AddHours(20), "Already shown today");
Check(EveningReminderPlan.Next(today.AddHours(18), "20:00", false, "2026-10-11") == today.AddHours(20), "Previous day does not block");
foreach (var invalid in new[] { "24:00", "-01:00", "wrong", "20:60" })
    Check(EveningReminderPlan.Next(today, invalid, false, "") is null, "Reject " + invalid);
Check(EveningReminderPlan.IsDue(today.AddHours(21), today.AddHours(20), ""), "Delayed same-day delivery");
Check(!EveningReminderPlan.IsDue(today.AddHours(19), today.AddHours(20), ""), "Early delivery");
Check(!EveningReminderPlan.IsDue(today.AddHours(21), today.AddHours(20), "2026-10-12"), "Duplicate delivery");
Check(!EveningReminderPlan.IsDue(today.AddDays(1), today.AddHours(20), ""), "Stale previous-day delivery");
var delayedEvening = today.AddHours(20);
var afterEvening = today.AddHours(21);
Check(EveningReminderPlan.Next(afterEvening, "20:00", false, "", delayedEvening) == delayedEvening,
    "Logging below the goal keeps the delayed evening slot eligible for delivery today");
Check(EveningReminderPlan.Next(afterEvening, "20:00", true, "", delayedEvening) == delayedEvening.AddDays(1),
    "Logging up to the goal supersedes the delayed evening slot");
Check(EveningReminderPlan.Next(afterEvening, "20:00", false, "2026-10-12", delayedEvening) == delayedEvening.AddDays(1),
    "An already shown evening reminder cannot be kept pending");
Check(EveningReminderPlan.Next(afterEvening, "19:00", false, "", delayedEvening) == today.AddDays(1).AddHours(19),
    "Changing the configured time invalidates the previous evening slot");
var monday = new DateTime(2026, 10, 12);
CustomReminder Reminder() => new() { Title = "Vitamin D", Times = ["20:00", "08:00"], Days = Enum.GetValues<DayOfWeek>().ToList() };
var custom = Reminder();
custom.Validate();
Check(LocalNext(custom, monday.AddHours(7)) == monday.AddHours(8), "Unsorted times choose earliest");
Check(CustomReminderPlan.IsValidDue(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds()),
    "A representable upcoming custom reminder timestamp can be restored");
Check(!CustomReminderPlan.IsValidDue(long.MaxValue) && !CustomReminderPlan.IsValidDue(long.MinValue) &&
    !CustomReminderPlan.IsValidDue(0), "Corrupted custom reminder timestamps are rejected before conversion");
Check(LocalNext(custom, monday.AddHours(8)) == monday.AddHours(20), "Boundary advances to evening");
Check(LocalNext(custom, monday.AddHours(21)) == monday.AddDays(1).AddHours(8), "Next day");
custom.Enabled = false;
Check(LocalNext(custom, monday) is null, "Disabled custom reminder");
custom.Enabled = true;
custom.Days = [DayOfWeek.Monday];
Check(LocalNext(custom, monday.AddHours(21)) == monday.AddDays(7).AddHours(8), "Weekly rollover");
custom.Days = [DayOfWeek.Sunday];
Check(LocalNext(custom, monday) == monday.AddDays(6).AddHours(8), "Selected day only");
custom.Days = [DayOfWeek.Thursday];
Check(LocalNext(custom, new DateTime(2026, 12, 31, 21, 0, 0)) == new DateTime(2027, 1, 7, 8, 0, 0), "Year rollover");
var invalidEdits = new Action<CustomReminder>[] {
    r => r.Title = " ", r => r.Title = new string('x', 101), r => r.Note = new string('x', 501),
    r => r.Id = "bad", r => r.Times = [], r => r.Times = ["24:00"], r => r.Times = ["8:00"],
    r => r.Times = ["08:00", "08:00"], r => r.Times = ["20:60"],
    r => r.Days = [], r => r.Days = [(DayOfWeek)9], r => r.Days = [DayOfWeek.Monday, DayOfWeek.Monday]
};
foreach (var edit in invalidEdits)
{
    var invalid = Reminder();
    edit(invalid);
    var rejected = false;
    try { invalid.Validate(); } catch (InvalidDataException) { rejected = true; }
    Check(rejected, "Reject invalid custom reminder");
}
var serialized = System.Text.Json.JsonSerializer.Serialize(Reminder());
var restored = System.Text.Json.JsonSerializer.Deserialize<CustomReminder>(serialized)!;
restored.Validate();
Check(LocalNext(restored, monday.AddHours(7)) == monday.AddHours(8), "JSON roundtrip preserves schedule");
var bratislava = TimeZoneInfo.FindSystemTimeZoneById("Europe/Bratislava");
var dst = Reminder();
dst.Times = ["03:15", "02:30"];
Check(LocalNext(dst, new DateTime(2026, 3, 29, 1, 0, 0), bratislava) == new DateTime(2026, 3, 29, 3, 0, 0), "Spring missing time moves forward");
Check(LocalNext(dst, new DateTime(2026, 3, 29, 3, 0, 0), bratislava) == new DateTime(2026, 3, 29, 3, 15, 0), "Next spring occurrence");
Check(LocalNext(dst, new DateTime(2026, 10, 25, 1, 0, 0), bratislava) == new DateTime(2026, 10, 25, 2, 30, 0), "Autumn local time retained");
DateTimeOffset Instant(string value) => DateTimeOffset.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
var repeated = Reminder();
repeated.Times = ["02:30"];
var secondOccurrence = Instant("2026-10-25T02:30:00+01:00");
foreach (var now in new[] {
    "2026-10-25T01:00:00+02:00", "2026-10-25T02:10:00+02:00",
    "2026-10-25T02:30:00+02:00", "2026-10-25T02:50:00+02:00", "2026-10-25T02:10:00+01:00" })
{
    var next = CustomReminderPlan.Next(repeated, Instant(now), bratislava);
    Check(next == secondOccurrence && next.Value.Offset == TimeSpan.FromHours(1),
        "Fall repeated hour selects later UTC occurrence from " + now);
}
Check(CustomReminderPlan.Next(repeated, secondOccurrence, bratislava) == Instant("2026-10-26T02:30:00+01:00"),
    "Delivered fall occurrence advances to next day without duplicate");
Check(CustomReminderPlan.Next(repeated, secondOccurrence.AddMinutes(1), bratislava) == Instant("2026-10-26T02:30:00+01:00"),
    "After repeated hour does not select a past instant");
Check(CustomReminderPlan.Next(repeated, Instant("2026-03-29T01:00:00+01:00"), bratislava) == Instant("2026-03-29T03:00:00+02:00"),
    "Spring skipped time resolves to first valid minute with correct UTC offset");
Check(CustomReminderPlan.Next(repeated, Instant("2026-10-25T00:10:00Z"), TimeZoneInfo.Utc) == Instant("2026-10-25T02:30:00Z"),
    "Explicit UTC zone is independent from the host time zone");
repeated.Enabled = false;
Check(CustomReminderPlan.Next(repeated, secondOccurrence, bratislava) is null, "Disabled DST reminder stays disabled");

DateTimeOffset? DayNext(DateTimeOffset now, long pending = 0, bool preserve = true, bool reached = false) =>
    DaytimeReminderPlan.Next(now, "08:00", "20:00", 8, reached, pending, preserve, bratislava);
var morning = Instant("2026-11-15T08:00:00+01:00");
var scheduled = DayNext(morning)!.Value;
Check(scheduled == morning.AddMinutes(90), "Daytime interval starts at 90 minutes");
var pendingUtc = scheduled.ToUnixTimeMilliseconds();
foreach (var minutes in new[] { 1, 30, 89, 90, 100 })
    Check(DayNext(morning.AddMinutes(minutes), pendingUtc) == scheduled,
        "Opening/resuming the app preserves the pending alarm at minute " + minutes);
Check(DayNext(morning.AddMinutes(30), pendingUtc, preserve: false) == morning.AddMinutes(120),
    "Water entry intentionally postpones the next reminder");
Check(DayNext(scheduled, pendingUtc, preserve: false) == scheduled.AddMinutes(90),
    "Alarm delivery advances instead of rescheduling the delivered occurrence");
Check(DayNext(morning.AddMinutes(30), pendingUtc, reached: true) == morning.AddDays(1),
    "Goal completion supersedes a same-day pending alarm");
Check(DayNext(morning.AddMinutes(40), morning.AddDays(1).ToUnixTimeMilliseconds()) == morning.AddDays(1),
    "Reopening after goal completion keeps tomorrow's morning alarm");
Check(DayNext(morning.AddHours(13), pendingUtc) == morning.AddDays(1), "Missed alarm after daily window advances to tomorrow");
Check(DayNext(morning, scheduled.AddDays(-1).ToUnixTimeMilliseconds()) == scheduled,
    "Yesterday's pending alarm is not preserved");
Check(DayNext(morning.AddMinutes(-30)) == morning, "Before window chooses today's start");
Check(DaytimeReminderPlan.Next(morning, "20:00", "08:00", 8, false, zone: bratislava) is null,
    "Invalid daily range is not scheduled");
Check(DaytimeReminderPlan.Next(morning, "08:00", "09:00", 16, false, zone: bratislava) == morning.AddMinutes(45),
    "High frequency still respects the 45 minute minimum");

var reminders = Enumerable.Range(0, 99).Select(_ => Reminder()).ToList();
Check(CustomReminder.TryUpdateList(reminders, Reminder(), out var hundred, out var error) &&
    error.Length == 0 && hundred.Count == 100, "Accept 100th custom reminder");
reminders = hundred;
var listBefore = System.Text.Json.JsonSerializer.Serialize(reminders);
Check(!CustomReminder.TryUpdateList(reminders, Reminder(), out var rejectedList, out var limitMessage) &&
    limitMessage.Contains("100"), "101st reminder returns a validation message instead of escaping as an exception");
Check(System.Text.Json.JsonSerializer.Serialize(reminders) == listBefore && ReferenceEquals(rejectedList, reminders),
    "Rejected extra reminder leaves the original collection unchanged");
var editAtLimit = Reminder();
editAtLimit.Id = reminders[0].Id;
editAtLimit.Title = "Edited at limit";
Check(CustomReminder.TryUpdateList(reminders, editAtLimit, out var editedList, out _) &&
    editedList.Count == 100 && editedList.Single(r => r.Id == editAtLimit.Id).Title == "Edited at limit",
    "Editing an existing reminder remains possible at the limit");
var invalidAtLimit = Reminder();
invalidAtLimit.Title = "";
Check(!CustomReminder.TryUpdateList(reminders, invalidAtLimit, out _, out var validationMessage) &&
    validationMessage.Length > 0, "Invalid editor fields return a validation message");
reminders.RemoveAt(0);
Check(CustomReminder.TryUpdateList(reminders, Reminder(), out var afterDeletion, out _) && afterDeletion.Count == 100,
    "Deleting one reminder makes room for another");
Console.WriteLine($"{checks}/{checks} reminder checks passed.");
