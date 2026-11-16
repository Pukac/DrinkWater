using System.Globalization;

namespace DrinkWater.Android;

public sealed record ManualPlan(int GoalMl, int RemindersPerDay, string StartTime, string EndTime)
{
    public void Validate()
    {
        if (GoalMl is < 500 or > 5000 || RemindersPerDay is < 1 or > 16)
            throw new InvalidDataException("Zadaj ciel 500 az 5000 ml a 1 az 16 pripomienok.");
        if (!TimeSpan.TryParseExact(StartTime, @"hh\:mm", CultureInfo.InvariantCulture, out var start) ||
            !TimeSpan.TryParseExact(EndTime, @"hh\:mm", CultureInfo.InvariantCulture, out var end) || end <= start)
            throw new InvalidDataException("Zadaj casy HH:mm (00:00 az 23:59), koniec neskor ako zaciatok v rovnakom dni.");
    }
}
