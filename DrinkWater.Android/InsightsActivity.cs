using Android.App;
using Android.Content;
using Android.OS;
using Android.Widget;
using Android.Views;

namespace DrinkWater.Android;

[Activity(Label = "@string/screen_insights_title", Exported = false, Theme = "@style/MainTheme")]
public class InsightsActivity : LocalizedActivity
{
    private const string PreferencesName = "drinkwater.preferences";

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        try { LoadInsights(); }
        catch (Exception ex) when (StorageRecovery.IsStorageError(ex)) { StorageRecovery.Show(this); }
    }

    private void LoadInsights()
    {
        SetContentView(Resource.Layout.activity_insights);
        ScreenInsets.Apply(FindViewById<ViewGroup>(global::Android.Resource.Id.Content)!.GetChildAt(0)!);

        var preferences = GetSharedPreferences(PreferencesName, FileCreationMode.Private)!;
        var state = AppStateStorage.Load(preferences);
        state.ResetForToday();
        var insights = state.GenerateInsights();

        FindViewById<TextView>(Resource.Id.insightSummaryText)!.Text = insights.Recommendation;
        FindViewById<TextView>(Resource.Id.card7Text)!.Text = BuildCardText(GetString(Resource.String.screen_days_7), insights.Stats7);
        FindViewById<TextView>(Resource.Id.card30Text)!.Text = BuildCardText(GetString(Resource.String.screen_days_30), insights.Stats30);
        FindViewById<TextView>(Resource.Id.trendText)!.Text = BuildTrendText(insights);
        FindViewById<TextView>(Resource.Id.dayPartInsightText)!.Text = BuildDayPartInsight(insights.Stats30.DayParts);

        var chart7 = FindViewById<DailyBarChartView>(Resource.Id.chart7View)!;
        chart7.Points = insights.Stats7.ChartPoints;
        chart7.Invalidate();

        var chart30 = FindViewById<DailyBarChartView>(Resource.Id.chart30View)!;
        chart30.Points = insights.Stats30.ChartPoints;
        chart30.Invalidate();

        // Canvas charts are decorative for accessibility; expose the same values as text rows.
        AddChartTable(chart7, insights.Stats7.ChartPoints, GetString(Resource.String.screen_days_7));
        AddChartTable(chart30, insights.Stats30.ChartPoints, GetString(Resource.String.screen_days_30));

        FindViewById<Button>(Resource.Id.closeInsightsButton)!.Click += (_, _) => Finish();
    }

    private void AddChartTable(DailyBarChartView chart, List<ChartPoint> points, string period)
    {
        chart.ImportantForAccessibility = ImportantForAccessibility.No;
        var parent = (LinearLayout)chart.Parent!;
        var rows = new LinearLayout(this) { Orientation = Orientation.Vertical, Visibility = ViewStates.Gone };
        foreach (var point in points)
            rows.AddView(new TextView(this)
            {
                Text = point.GoalMl > 0
                    ? FormatText(Resource.String.screen_chart_row_goal, point.Label, point.ConsumedMl, point.GoalMl)
                    : FormatText(Resource.String.screen_chart_row_no_goal, point.Label, point.ConsumedMl),
                TextSize = 16
            });
        var toggle = new Button(this) { Text = FormatText(Resource.String.screen_show_chart, period) };
        toggle.Click += (_, _) =>
        {
            var show = rows.Visibility != ViewStates.Visible;
            rows.Visibility = show ? ViewStates.Visible : ViewStates.Gone;
            toggle.Text = FormatText(show ? Resource.String.screen_hide_chart : Resource.String.screen_show_chart, period);
        };
        parent.AddView(toggle);
        parent.AddView(rows);
    }

    private string BuildCardText(string title, HydrationStats stats)
    {
        return string.Join(
            System.Environment.NewLine,
            [
                title,
                FormatText(Resource.String.screen_average_day, stats.AveragePerDayMl),
                FormatText(Resource.String.screen_goal_days, stats.GoalHitDays, stats.WindowDays),
                FormatText(Resource.String.screen_consistency, stats.ConsistencyPercent),
                GetString(Resource.String.screen_average_explanation)
            ]);
    }

    private string BuildTrendText(InsightSummary insights)
    {
        var trend7 = DescribeTrend(insights.Stats7.TrendMl);
        var trend30 = DescribeTrend(insights.Stats30.TrendMl);

        return string.Join(
            System.Environment.NewLine,
            [
                GetString(Resource.String.screen_streak_trend),
                FormatText(Resource.String.screen_goal_streak, insights.Stats30.CurrentStreak),
                FormatText(Resource.String.screen_trend_7, trend7),
                FormatText(Resource.String.screen_trend_30, trend30)
            ]);
    }

    private string BuildDayPartInsight(DayPartStats stats)
    {
        if (stats.MorningMl + stats.NoonMl + stats.EveningMl == 0)
            return GetString(Resource.String.screen_no_timed_entries);
        var weakest = GetString(Resource.String.screen_morning_window);
        var weakestValue = stats.MorningMl;

        if (stats.NoonMl < weakestValue)
        {
            weakest = GetString(Resource.String.screen_midday_window);
            weakestValue = stats.NoonMl;
        }

        if (stats.EveningMl < weakestValue)
        {
            weakest = GetString(Resource.String.screen_evening_window);
        }

        return string.Join(
            System.Environment.NewLine,
            [
                GetString(Resource.String.screen_daily_distribution),
                FormatText(Resource.String.screen_morning_intake, stats.MorningMl),
                FormatText(Resource.String.screen_midday_intake, stats.NoonMl),
                FormatText(Resource.String.screen_evening_intake, stats.EveningMl),
                FormatText(Resource.String.screen_lowest_explanation, weakest)
            ]);
    }

    private string DescribeTrend(int trendMl)
    {
        if (trendMl > 120) return FormatText(Resource.String.screen_trend_up, trendMl);
        if (trendMl < -120) return FormatText(Resource.String.screen_trend_down, Math.Abs(trendMl));
        return GetString(Resource.String.screen_stable);
    }
}
