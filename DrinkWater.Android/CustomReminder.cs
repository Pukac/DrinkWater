using System.Globalization;

namespace DrinkWater.Android;

public sealed class CustomReminder
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Title { get; set; } = "";
    public string Note { get; set; } = "";
    public bool Enabled { get; set; } = true;
    public List<string> Times { get; set; } = [];
    public List<DayOfWeek> Days { get; set; } = [];

    public void Validate()
    {
        if (!Guid.TryParseExact(Id, "N", out _) || string.IsNullOrWhiteSpace(Title) || Title.Length > 100 ||
            Note is null || Note.Length > 500 || Times is null || Times.Count is < 1 or > 16 ||
            Times.Distinct().Count() != Times.Count || Times.Any(t => !TryTime(t, out _)) ||
            Days is null || Days.Count is < 1 or > 7 || Days.Distinct().Count() != Days.Count ||
            Days.Any(d => !Enum.IsDefined(d)))
            throw new InvalidDataException("Vypln nazov, platne casy HH:mm a aspon jeden den. Casy sa nesmu opakovat.");
    }

    public static bool TryTime(string? value, out TimeSpan time) =>
        TimeSpan.TryParseExact(value, @"hh\:mm", CultureInfo.InvariantCulture, out time);

    public static void ValidateAll(List<CustomReminder> reminders)
    {
        if (reminders is null || reminders.Count > 100 || reminders.Any(r => r is null) ||
            reminders.Select(r => r.Id).Distinct().Count() != reminders.Count)
            throw new InvalidDataException("Neplatny zoznam pripomienok (maximum 100).");
        foreach (var reminder in reminders) reminder.Validate();
    }

    public static bool TryUpdateList(List<CustomReminder> current, CustomReminder updated,
        out List<CustomReminder> result, out string error)
    {
        result = current;
        try
        {
            updated.Validate();
            var candidate = current.Where(r => r.Id != updated.Id).Append(updated).ToList();
            ValidateAll(candidate);
            result = candidate;
            error = "";
            return true;
        }
        catch (InvalidDataException ex)
        {
            error = ex.Message;
            return false;
        }
    }
}

public static class CustomReminderPlan
{
    public static bool IsValidDue(long timestamp) =>
        timestamp > 0 && timestamp <= DateTimeOffset.MaxValue.ToUnixTimeMilliseconds();

    // Calendar days preserve the selected local time across daylight-saving changes.
    public static DateTimeOffset? Next(CustomReminder reminder, DateTimeOffset now, TimeZoneInfo? timeZone = null)
    {
        if (!reminder.Enabled) return null;
        timeZone ??= TimeZoneInfo.Local;
        var localDate = TimeZoneInfo.ConvertTime(now, timeZone).Date;
        for (var offset = 0; offset <= 7; offset++)
        {
            var day = localDate.AddDays(offset);
            if (!reminder.Days.Contains(day.DayOfWeek)) continue;
            var candidates = new List<DateTimeOffset>();
            foreach (var time in reminder.Times)
            {
                if (!CustomReminder.TryTime(time, out var parsed)) continue;
                var candidate = ReminderTime.Resolve(day.Add(parsed), timeZone);
                if (candidate > now) candidates.Add(candidate);
            }
            if (candidates.Count > 0) return candidates.Min();
        }
        return null;
    }
}
