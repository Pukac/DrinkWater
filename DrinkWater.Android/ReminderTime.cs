namespace DrinkWater.Android;

public static class ReminderTime
{
    public static DateTimeOffset Resolve(DateTime localTime, TimeZoneInfo zone)
    {
        var time = DateTime.SpecifyKind(localTime, DateTimeKind.Unspecified);
        while (zone.IsInvalidTime(time)) time = time.AddMinutes(1);
        // The smaller offset selects the later instant when the clock repeats.
        var offset = zone.IsAmbiguousTime(time)
            ? zone.GetAmbiguousTimeOffsets(time).Min()
            : zone.GetUtcOffset(time);
        return new DateTimeOffset(time, offset);
    }
}
