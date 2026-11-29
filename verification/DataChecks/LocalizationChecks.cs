using System.Globalization;
using System.Text.Json;
using System.Xml.Linq;
using DrinkWater.Android;

internal static class LocalizationChecks
{
    public static void Run(Action<bool, string> check)
    {
        var originalCulture = CultureInfo.CurrentUICulture;
        try
        {
            CheckSavedEstimate(check);
            CheckVersionOne(check);
            CheckAndroidResources(check);
        }
        finally
        {
            CultureInfo.CurrentUICulture = originalCulture;
        }
    }

    private static void CheckSavedEstimate(Action<bool, string> check)
    {
        var day = new DateTime(2026, 11, 20);
        var state = AppState.CreateDefault(day);
        state.Name = "Ľubica";
        state.BirthDate = "1971-11-21"; // Age 54 on submission.
        state.UpdateRecommendation(day);
        state.ApplyManualPlan(new ManualPlan(1900, 4, "09:00", "20:00"), day);
        state.AddConsumed(330, day);
        var saved = JsonSerializer.Serialize(state);
        foreach (var sk in new[] { false, true, false })
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(sk ? "sk-SK" : "en-US");
            check(HydrationCalculator.CalculateAge("21. 11. 1971", day) == 54 &&
                HydrationCalculator.CalculateAge("04.05.1971", new DateTime(2026, 5, 3)) == 54,
                "Previously entered Slovak birthdates keep their original day/month order");
            var text = state.GetRecommendationText();
            check(text.Notes.Contains("Ľubica") && text.Notes.Contains("2700") &&
                text.Notes.Contains(sk ? "Odhad" : "estimated", StringComparison.OrdinalIgnoreCase),
                "The translated estimate retains its original name and goal after a manual edit");
            check(text.ElementProfile.Contains(sk ? "Oheň" : "Fire") &&
                !text.Breakdown.Contains("55") && text.SafetyMessage.Contains(sk ? "vhodnosť" : "suitable"),
                "The stored age rule and health explanation survive the language change");
            check(state.GenerateInsights(day).Recommendation.Contains(sk ? "častí dňa" : "parts of the day") &&
                state.CalculateStats(7, day).ChartPoints.Last().Label == (sk ? "20.11" : "11/20"),
                "Insights and dates use the selected language");
            try { new ManualPlan(199, 3, "08:00", "09:00").Validate(); throw new Exception("Invalid goal accepted"); }
            catch (InvalidDataException ex)
            {
                check(ex.Message.Contains(sk ? "cieľ" : "goal"), "Validation errors follow the presentation language");
            }
            check(JsonSerializer.Serialize(state) == saved, "Rendering both languages never writes the plan, history or estimate");
        }
    }

    private static void CheckVersionOne(Action<bool, string> check)
    {
        var day = new DateTime(2023, 1, 7);
        var state = AppState.CreateDefault(day);
        state.Name = "Žofia";
        state.GoalMl = 1900;
        state.RecommendedGoalMl = 2850;
        state.RecommendedRemindersPerDay = 10;
        state.RecommendationTextVersion = 1;
        state.RecommendationBreakdown = "Zaklad podla vahy: 2100 ml\n+150 ml vek 55+ (pravidlo orientacneho modelu)";
        state.DiscardOutdatedRecommendation();
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("sk-SK");
        var sk = state.GetRecommendationText();
        check(sk.Notes.Contains("Žofia") && sk.Notes.Contains("2850 ml") && sk.Breakdown.Contains("+150 ml za vek"),
            "The v1 estimate keeps its snapshot and renders with Slovak accents");
        state.HasFluidRestriction = true;
        state.UpdateRecommendation(day);
        state.ApplyManualPlan(new ManualPlan(1600, 4, "09:00", "20:00"), day);
        var reloaded = JsonSerializer.Deserialize<AppState>(JsonSerializer.Serialize(state))!;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
        var en = reloaded.GetRecommendationText();
        check(en.Notes.Contains("No automatic estimate") && en.Breakdown.Contains("1900 ml") &&
            reloaded.GoalMl == 1600, "A translated restricted result keeps the previous retained goal without reapplying it");
    }

    private static void CheckAndroidResources(Action<bool, string> check)
    {
        var root = Path.Combine(AppContext.BaseDirectory, "LocaleResources");
        var en = Catalog("values");
        var sk = Catalog("values-sk");
        check(en.Keys.ToHashSet().SetEquals(sk.Keys), "Every translatable Android string and list has a Slovak counterpart");
        foreach (var (key, english) in en)
        {
            var slovak = sk[key];
            check(english.Name == slovak.Name && english.Elements().Count() == slovak.Elements().Count() &&
                !string.IsNullOrWhiteSpace(slovak.Value), "Android translation or option list is incomplete: " + key);
            var placeholders = @"\{\d+(?:[^}]*)\}|%\d+\$[ds]";
            string[] Arguments(XElement value) => System.Text.RegularExpressions.Regex.Matches(value.Value, placeholders)
                .Select(m => m.Value).Order().ToArray();
            check(Arguments(english).SequenceEqual(Arguments(slovak)), "Android translations use the same arguments: " + key);
        }
        Dictionary<string, XElement> Catalog(string directory) => Directory.GetFiles(Path.Combine(root, directory), "*.xml")
            .SelectMany(file => XDocument.Load(file).Root!.Elements())
            .Where(e => (e.Name == "string" || e.Name == "string-array") &&
                (string?)e.Attribute("translatable") != "false")
            .ToDictionary(e => e.Attribute("name")!.Value);
    }
}
