using System.Globalization;
using System.Text.Json;

namespace DrinkWater.Android;

// The Android adapter and the in-memory regression fixture implement the same boundary.
public interface IStatePreferences
{
    bool Contains(string key);
    string? GetString(string key);
    void Commit(IReadOnlyDictionary<string, string?> changes);
}

public sealed class AppStateStore(IStatePreferences preferences)
{
    public const string StateKey = "app_state_json";
    public const string CustomRemindersKey = "custom_reminders_json";
    public const string DrinkTokenKey = "notification_drink_token";
    // Every state writer runs in the app's single process, including backup restore.
    private static readonly object Gate = new();

    public AppState Load()
    {
        lock (Gate) return ReadState();
    }

    public AppState Update(Action<AppState> change, Action<AppState>? afterCommit = null)
    {
        lock (Gate)
        {
            var state = ReadState();
            change(state);
            CommitState(state);
            afterCommit?.Invoke(state);
            return state;
        }
    }

    public AppState? RecordNotificationDrink(string? token, Action<AppState> plan, DateTime? localNow = null,
        Action<AppState>? afterCommit = null)
    {
        lock (Gate)
        {
            if (string.IsNullOrEmpty(token) || preferences.GetString(DrinkTokenKey) != token) return null;
            var state = ReadState();
            state.AddConsumed(250, localNow);
            plan(state);
            // Recording the dose and consuming its token are one preferences commit.
            CommitState(state, new Dictionary<string, string?> { [DrinkTokenKey] = null });
            afterCommit?.Invoke(state);
            return state;
        }
    }

    public AppState Restore(WaterBackup backup, bool replaceDamagedState, DateTime? localNow = null)
    {
        lock (Gate)
        {
            AppState current;
            try { current = ReadState(); }
            catch (InvalidDataException) when (replaceDamagedState)
            {
                // Only an explicitly confirmed restore may replace unreadable local data.
                current = AppState.CreateDefault(localNow);
            }
            var restored = backup.PrepareRestore(current, localNow);
            CommitState(restored.State, new Dictionary<string, string?> {
                [CustomRemindersKey] = JsonSerializer.Serialize(restored.CustomReminders),
                [DrinkTokenKey] = null,
                ["custom_reminders_due"] = null,
                ["custom_reminder_generation"] = null,
                ["custom_reminder_signatures"] = null
            });
            return restored.State;
        }
    }

    public string ExportRecoveryCopy()
    {
        lock (Gate)
        {
            // Preserve even malformed JSON verbatim inside strings. This is not a WaterBackup.
            return JsonSerializer.Serialize(new {
                Format = "DrinkWaterRecovery", Version = 1,
                HasAppState = preferences.Contains(StateKey),
                HasCustomReminders = preferences.Contains(CustomRemindersKey),
                AppStateJson = preferences.GetString(StateKey),
                CustomRemindersJson = preferences.GetString(CustomRemindersKey)
            }, new JsonSerializerOptions { WriteIndented = true });
        }
    }

    private AppState ReadState()
    {
        // An absent key is the only first-run case; empty, null and malformed values are errors.
        if (!preferences.Contains(StateKey)) return AppState.CreateDefault();
        try
        {
            var json = preferences.GetString(StateKey);
            if (string.IsNullOrWhiteSpace(json)) throw new InvalidDataException(DomainText.Get("StorageEmpty"));
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object ||
                new[] { "LastTrackedDate", "ConsumedMl", "GoalMl", "RemindersPerDay", "StartTime", "EndTime", "History" }
                    .Any(key => !root.TryGetProperty(key, out _)))
                throw new InvalidDataException(DomainText.Get("StorageMissing"));
            var state = root.Deserialize<AppState>()
                ?? throw new InvalidDataException(DomainText.Get("StorageInvalid"));
            Validate(state);
            // Derived text is migrated in memory; a read never writes defaults or recalculates a plan.
            state.DiscardOutdatedRecommendation();
            return state;
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException(DomainText.Get("StorageReadFailed"), ex);
        }
    }

    private void CommitState(AppState state, Dictionary<string, string?>? changes = null)
    {
        Validate(state);
        changes ??= [];
        changes[StateKey] = JsonSerializer.Serialize(state);
        preferences.Commit(changes);
    }

    private static void Validate(AppState state)
    {
        static bool Date(string? value) => DateTime.TryParseExact(value, "yyyy-MM-dd",
            CultureInfo.InvariantCulture, DateTimeStyles.None, out _);
        new ManualPlan(state.GoalMl, state.RemindersPerDay, state.StartTime, state.EndTime).Validate();
        if (!Date(state.LastTrackedDate) || state.ConsumedMl is < 0 or > 1000000 || state.NextReminderUtc < 0 ||
            state.NextReminderUtc > DateTimeOffset.MaxValue.ToUnixTimeMilliseconds() ||
            !CustomReminder.TryTime(state.EveningReminderTime, out _) ||
            (state.LastEveningReminderDate != "" && !Date(state.LastEveningReminderDate)) ||
            state.History is null || state.History.Count > 120 || state.Schedule is null || state.ActiveReminderSchedule is null ||
            state.Schedule.Count > 16 || state.ActiveReminderSchedule.Count > 16 ||
            state.Schedule.Any(t => !CustomReminder.TryTime(t, out _)) ||
            state.ActiveReminderSchedule.Any(t => !CustomReminder.TryTime(t, out _)) ||
            !double.IsFinite(state.WeightKg) || !double.IsFinite(state.HeightCm) ||
            new[] { state.Name, state.BirthDate, state.Sex, state.Activity, state.Climate, state.SweatLevel,
                state.BodySignal, state.Dosha, state.ElementProfile, state.RecommendationNotes,
                state.RecommendationBreakdown, state.SafetyMessage, state.ActiveReminderSummary }.Any(s => s is null))
            throw new InvalidDataException(DomainText.Get("SettingsInvalid"));

        var dates = new HashSet<string>();
        foreach (var day in state.History)
        {
            // Local storage has no backup file/event-count limits: do not reject a large valid history.
            if (day is null || !Date(day.Date) || !dates.Add(day.Date) || day.ConsumedMl is < 0 or > 1000000 ||
                day.GoalMl is < 500 or > 5000 || day.Events is null ||
                day.Events.Any(e => e is null || e.AmountMl <= 0 || !CustomReminder.TryTime(e.Time, out _)) ||
                day.Events.Sum(e => (long)e.AmountMl) > day.ConsumedMl ||
                (day.Date == state.LastTrackedDate && day.ConsumedMl != state.ConsumedMl))
                throw new InvalidDataException(DomainText.Get("HistoryInvalid"));
        }
    }
}
