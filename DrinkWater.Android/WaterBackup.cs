using System.Globalization;
using System.Text;
using System.Text.Json;

namespace DrinkWater.Android;

public sealed class WaterBackup
{
    public string Format { get; set; } = "DrinkWater";
    public int Version { get; set; } = 2;
    public List<CustomReminder> CustomReminders { get; set; } = [];
    public int GoalMl { get; set; }
    public int RemindersPerDay { get; set; }
    public string StartTime { get; set; } = "";
    public string EndTime { get; set; } = "";
    public string EveningReminderTime { get; set; } = "20:00";
    public List<DailyHydrationRecord> History { get; set; } = [];

    public static WaterBackup From(AppState state) => new() {
        GoalMl = state.GoalMl, RemindersPerDay = state.RemindersPerDay,
        StartTime = state.StartTime, EndTime = state.EndTime, History = state.History,
        EveningReminderTime = state.EveningReminderTime
    };

    public void Validate()
    {
        bool Time(string value, out TimeSpan time) => TimeSpan.TryParseExact(value, @"hh\:mm", CultureInfo.InvariantCulture, out time);
        new ManualPlan(GoalMl, RemindersPerDay, StartTime, EndTime).Validate();
        if (Format != "DrinkWater" || Version is < 1 or > 2 ||
            !Time(EveningReminderTime, out _) || History is null || History.Count > 120)
            throw new InvalidDataException(DomainText.Get("BackupInvalid"));
        if (Version == 1) CustomReminders = [];
        CustomReminder.ValidateAll(CustomReminders);
        var dates = new HashSet<string>();
        foreach (var day in History)
        {
            // Clock/time-zone changes can leave valid records dated after the current local day.
            if (day is null || !DateTime.TryParseExact(day.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out _) || !dates.Add(day.Date) ||
                day.ConsumedMl < 0 || day.ConsumedMl > 1000000 || day.GoalMl < 500 || day.GoalMl > 5000 ||
                day.Events is null || day.Events.Count > 5000)
                throw new InvalidDataException(DomainText.Get("BackupDayInvalid"));
            if (day.Events.Any(e => e is null || !Time(e.Time, out _) || e.AmountMl <= 0 || e.AmountMl > 1000000) ||
                day.Events.Sum(e => (long)e.AmountMl) > day.ConsumedMl)
                throw new InvalidDataException(DomainText.Get("BackupEntriesInvalid"));
        }
    }

    public string ToCsv()
    {
        var text = new StringBuilder("typ;datum;cas;objem_ml;ciel_ml\r\n");
        foreach (var day in History.OrderBy(x => x.Date))
        {
            text.AppendLine($"den;{day.Date};;{day.ConsumedMl};{day.GoalMl}");
            foreach (var e in day.Events)
                text.AppendLine($"davka;{day.Date};{e.Time};{e.AmountMl};");
        }
        return text.ToString();
    }

    public BackupRestorePlan PrepareRestore(AppState current, DateTime? localNow = null)
    {
        Validate();
        // Work on independent copies: cancelling the dialog or a failed commit must
        // not mutate the currently loaded state or the selected backup.
        var state = JsonSerializer.Deserialize<AppState>(JsonSerializer.Serialize(current))!;
        var copy = JsonSerializer.Deserialize<WaterBackup>(JsonSerializer.Serialize(this))!;
        state.History = copy.History;
        state.GoalMl = GoalMl;
        state.RemindersPerDay = RemindersPerDay;
        state.StartTime = StartTime;
        state.EndTime = EndTime;
        state.EveningReminderTime = EveningReminderTime;
        var today = (localNow ?? DateTime.Now).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        state.LastTrackedDate = today;
        state.ConsumedMl = state.History.FirstOrDefault(x => x.Date == today)?.ConsumedMl ?? 0;
        state.Schedule = HydrationCalculator.BuildSchedule(StartTime, EndTime, RemindersPerDay);
        state.RemindersEnabled = false;
        state.EveningReminder = false;
        state.LastEveningReminderDate = "";
        state.NextReminderUtc = 0;
        state.ActiveReminderSchedule = [];
        state.ActiveReminderSummary = string.Empty;
        foreach (var reminder in copy.CustomReminders) reminder.Enabled = false;
        return new BackupRestorePlan(state, copy.CustomReminders);
    }
}

public sealed record BackupRestorePlan(AppState State, List<CustomReminder> CustomReminders);
