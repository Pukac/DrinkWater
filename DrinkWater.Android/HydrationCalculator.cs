using System.Globalization;
using static DrinkWater.Android.DomainText;

namespace DrinkWater.Android;

public static class HydrationCalculator
{
    public static HydrationRecommendation Generate(AppState state, DateTime? localNow = null) =>
        Generate(state, CalculateAge(state.BirthDate, (localNow ?? DateTime.Now).Date), useSavedEstimate: false);

    // Profile answers are committed only when the user explicitly submits the questionnaire.
    // Rendering an earlier result uses its original age and saved numbers, even after a manual plan edit.
    internal static HydrationRecommendation Generate(AppState state, int age, bool useSavedEstimate)
    {
        if (state.HasFluidRestriction || state.HasKidneyCondition || state.HasHeartCondition)
        {
            return new HydrationRecommendation(
                useSavedEstimate ? state.RecommendedGoalMl : state.GoalMl,
                useSavedEstimate ? state.RecommendedRemindersPerDay : state.RemindersPerDay,
                state.Schedule.ToList(),
                new RecommendationText(Get("RestrictedProfile"), Get("RestrictedNotes"),
                    Get("RestrictedBreakdown", useSavedEstimate ? state.RecommendedGoalMl : state.GoalMl), Get("RestrictedSafety")),
                PlanCalculated: false);
        }
        var bmi = state.WeightKg / Math.Pow(state.HeightCm / 100d, 2);
        var breakdown = new List<string>();
        var safetyNotes = new List<string>();

        var goal = state.WeightKg * 30d;
        breakdown.Add(Get("BaseWeight", Math.Round(state.WeightKg * 30d)));

        var ageAdjustment = age >= 55 ? 150 : 0;
        goal += ageAdjustment;
        if (ageAdjustment != 0)
        {
            breakdown.Add(Get("AgeFactor", ageAdjustment));
        }

        var activityAdjustment = state.Activity switch
        {
            "high" => 500,
            "medium" => 250,
            _ => 0
        };
        goal += activityAdjustment;
        if (activityAdjustment != 0)
        {
            breakdown.Add(Get("ActivityFactor", activityAdjustment));
        }

        var workoutAdjustment = (int)Math.Round(state.WorkoutMinutes * 4d);
        goal += workoutAdjustment;
        if (workoutAdjustment != 0)
        {
            breakdown.Add(Get("WorkoutFactor", workoutAdjustment, state.WorkoutMinutes));
        }

        var sweatAdjustment = state.SweatLevel switch
        {
            "high" => 350,
            "medium" => 150,
            _ => 0
        };
        goal += sweatAdjustment;
        if (sweatAdjustment != 0)
        {
            breakdown.Add(Get("SweatFactor", sweatAdjustment));
        }

        var climateAdjustment = state.Climate switch
        {
            "hot" => 400,
            "temperate" => 100,
            _ => -100
        };
        goal += climateAdjustment;
        breakdown.Add(Get("ClimateFactor", climateAdjustment));

        var coffeeAdjustment = state.CoffeeCups * 60;
        goal += coffeeAdjustment;
        if (coffeeAdjustment != 0)
        {
            breakdown.Add(Get("CoffeeFactor", coffeeAdjustment, state.CoffeeCups));
        }

        var alcoholAdjustment = state.AlcoholServings * 120;
        goal += alcoholAdjustment;
        if (alcoholAdjustment != 0)
        {
            breakdown.Add(Get("AlcoholFactor", alcoholAdjustment, state.AlcoholServings));
        }

        if (state.IsPregnantOrBreastfeeding)
        {
            goal += 300;
            breakdown.Add(Get("PregnancyFactor"));
            safetyNotes.Add(Get("PregnancyAdvice"));
        }

        if (bmi >= 28)
        {
            goal += 100;
            breakdown.Add(Get("BodyFactor"));
        }

        var finalGoal = useSavedEstimate ? state.RecommendedGoalMl : Clamp((int)Math.Round(goal / 50d) * 50, 1400, 4500);
        if (age < 18)
        {
            safetyNotes.Add(Get("ChildAdvice"));
        }

        var reminders = useSavedEstimate ? state.RecommendedRemindersPerDay : Clamp((int)Math.Round(finalGoal / 280d), 5, 12);
        var schedule = BuildSchedule("07:30", "20:30", reminders);
        var profile = BuildElementProfile(state);

        var notes = string.Join(
            System.Environment.NewLine,
            [
                string.IsNullOrWhiteSpace(state.Name) ? Get("EstimateLine", finalGoal, reminders) :
                    Get("NamedEstimateLine", state.Name, finalGoal, reminders),
                Get("ModelLimits"),
                Get("Wellness", Get(state.Dosha switch { "vata" => "Vata", "pitta" => "Pitta", "kapha" => "Kapha", _ => "Mixed" }),
                    Get(state.BodySignal switch { "dry" => "Dry", "heated" => "Heated", "heavy" => "Heavy", _ => "Balanced" }))
            ]);

        var breakdownText = string.Join(System.Environment.NewLine, breakdown);
        var safetyText = safetyNotes.Count == 0
            ? Get("NoRestrictions")
            : string.Join(System.Environment.NewLine, safetyNotes);

        return new HydrationRecommendation(
            finalGoal,
            reminders,
            schedule,
            new RecommendationText(Get("Elements", profile.Air, profile.Fire, profile.Water, profile.Earth, profile.Space),
                notes, breakdownText, safetyText));
    }

    public static List<string> BuildSchedule(string startTime, string endTime, int remindersPerDay)
    {
        if (!TimeSpan.TryParse(startTime, out var start))
        {
            start = new TimeSpan(8, 0, 0);
        }

        if (!TimeSpan.TryParse(endTime, out var end))
        {
            end = new TimeSpan(20, 0, 0);
        }

        if (remindersPerDay <= 1 || end <= start)
        {
            return [start.ToString(@"hh\:mm")];
        }

        var totalMinutes = (end - start).TotalMinutes;
        var interval = totalMinutes / (remindersPerDay - 1);

        return Enumerable.Range(0, remindersPerDay)
            .Select(index => start.Add(TimeSpan.FromMinutes(Math.Round(interval * index))).ToString(@"hh\:mm"))
            .ToList();
    }

    private static ElementProfile BuildElementProfile(AppState state)
    {
        var air = 20;
        var fire = 20;
        var water = 20;
        var earth = 20;
        var space = 20;

        if (state.Dosha == "vata")
        {
            air += 18;
            space += 16;
            water -= 10;
            earth -= 8;
        }

        if (state.Dosha == "pitta")
        {
            fire += 22;
            water += 8;
            air -= 6;
        }

        if (state.Dosha == "kapha")
        {
            water += 16;
            earth += 18;
            fire -= 8;
            space -= 6;
        }

        if (state.BodySignal == "dry")
        {
            air += 8;
            water -= 5;
        }

        if (state.BodySignal == "heated")
        {
            fire += 8;
            water += 4;
        }

        if (state.BodySignal == "heavy")
        {
            earth += 6;
            water += 5;
            air -= 4;
        }

        if (state.Climate == "hot")
        {
            fire += 6;
            water += 3;
        }

        if (state.Climate == "cool")
        {
            earth += 4;
            water -= 2;
        }

        var birthInfluence = DeriveBirthInfluence(state.BirthDate);
        air += birthInfluence.Air;
        fire += birthInfluence.Fire;
        water += birthInfluence.Water;
        earth += birthInfluence.Earth;
        space += birthInfluence.Space;

        var total = air + fire + water + earth + space;
        return new ElementProfile(
            (int)Math.Round(air * 100d / total),
            (int)Math.Round(fire * 100d / total),
            (int)Math.Round(water * 100d / total),
            (int)Math.Round(earth * 100d / total),
            (int)Math.Round(space * 100d / total));
    }

    private static ElementProfile DeriveBirthInfluence(string birthDate)
    {
        if (!TryBirthDate(birthDate, out var date))
        {
            return new ElementProfile(0, 0, 0, 0, 0);
        }

        var seed = ((date.Month * 31) + date.Day) % 5;
        return seed switch
        {
            0 => new ElementProfile(3, 1, 0, 1, 2),
            1 => new ElementProfile(1, 3, 1, 0, 2),
            2 => new ElementProfile(0, 1, 3, 2, 0),
            3 => new ElementProfile(1, 0, 1, 3, 1),
            _ => new ElementProfile(2, 1, 1, 0, 3)
        };
    }

    internal static int CalculateAge(string birthDate, DateTime today)
    {
        if (!TryBirthDate(birthDate, out var dob))
        {
            return 30;
        }

        var age = today.Year - dob.Year;
        if (dob.Date > today.AddYears(-age))
        {
            age--;
        }

        return age;
    }

    // The original Slovak form accepted dates typed with dots as well as the documented ISO date.
    private static bool TryBirthDate(string value, out DateTime date) =>
        DateTime.TryParseExact(value, ["yyyy-MM-dd", "d.M.yyyy", "d. M. yyyy"], CultureInfo.InvariantCulture,
            DateTimeStyles.AllowWhiteSpaces, out date) ||
        DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    private static int Clamp(int value, int min, int max) => Math.Min(max, Math.Max(min, value));

}

public sealed record HydrationRecommendation(
    int GoalMl,
    int RemindersPerDay,
    List<string> Schedule,
    RecommendationText Text,
    bool PlanCalculated = true);

public sealed record ElementProfile(int Air, int Fire, int Water, int Earth, int Space);

public sealed record RecommendationText(string ElementProfile, string Notes, string Breakdown, string SafetyMessage);
