namespace DrinkWater.Android;

public static class DaytimeReminderPlan
{
    public static DateTimeOffset? Next(DateTimeOffset now, string startTime, string endTime, int count,
        bool goalReached, long pendingUtc = 0, bool preservePending = true, TimeZoneInfo? zone = null)
    {
        zone ??= TimeZoneInfo.Local;
        if (!CustomReminder.TryTime(startTime, out var start) ||
            !CustomReminder.TryTime(endTime, out var end) || end <= start) return null;
        var local = TimeZoneInfo.ConvertTime(now, zone).DateTime;
        if (preservePending && !goalReached && pendingUtc > 0)
        {
            var pending = DateTimeOffset.FromUnixTimeMilliseconds(pendingUtc);
            var pendingLocal = TimeZoneInfo.ConvertTime(pending, zone).DateTime;
            if (pendingLocal.TimeOfDay >= start && pendingLocal.TimeOfDay <= end &&
                (pending > now || (pendingLocal.Date == local.Date && local.TimeOfDay <= end)))
                return pending;
        }
        var next = now.AddMinutes(Math.Max(45, (end - start).TotalMinutes / Math.Clamp(count, 1, 16)));
        if (local.TimeOfDay < start) next = ReminderTime.Resolve(local.Date.Add(start), zone);
        if (goalReached || TimeZoneInfo.ConvertTime(next, zone).Date != local.Date ||
            TimeZoneInfo.ConvertTime(next, zone).TimeOfDay > end)
            next = ReminderTime.Resolve(local.Date.AddDays(1).Add(start), zone);
        return next;
    }
}
