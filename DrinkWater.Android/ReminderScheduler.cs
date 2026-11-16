using Android.App;
using Android.Content;
using Android.Content.PM;

namespace DrinkWater.Android;

public static class ReminderScheduler
{
    public const string Preferences = "drinkwater.preferences";
    public static bool CanNotify(Context context) =>
        (!OperatingSystem.IsAndroidVersionAtLeast(33) ||
         context.CheckSelfPermission("android.permission.POST_NOTIFICATIONS") == Permission.Granted) &&
        ((NotificationManager?)context.GetSystemService(Context.NotificationService))?.AreNotificationsEnabled() == true;

    public static void Refresh(Context context, AppState state, bool preservePending = true)
    {
        var alarms = (AlarmManager?)context.GetSystemService(Context.AlarmService);
        if (alarms is null) return;
        // Cancel the old multi-alarm schedule as well as the current single alarm.
        for (var i = 0; i < 16; i++)
        {
            var old = PendingIntent.GetBroadcast(context, i,
                new Intent(context, typeof(ReminderReceiver)).SetAction(ReminderReceiver.ActionReminder),
                PendingIntentFlags.NoCreate | PendingIntentFlags.Immutable);
            if (old is null) continue;
            alarms.Cancel(old);
            old.Cancel();
        }
        var previousReminderUtc = state.NextReminderUtc;
        state.ActiveReminderSchedule = [];
        state.NextReminderUtc = 0;
        if (!state.RemindersEnabled || !CanNotify(context))
        {
            state.ActiveReminderSummary = state.RemindersEnabled
                ? "Povol upozornenia v nastaveniach telefonu."
                : "Pripomienky su vypnute.";
            ((NotificationManager?)context.GetSystemService(Context.NotificationService))?.Cancel(100);
            return;
        }
        var now = DateTime.Now;
        if (state.EveningReminder)
        {
            var nextEvening = EveningReminderPlan.Next(now, state.EveningReminderTime,
                state.ConsumedMl >= state.GoalMl, state.LastEveningReminderDate);
            if (nextEvening is null)
            {
                state.ActiveReminderSummary = "Nastav cas vecerneho upozornenia vo formate HH:mm.";
                return;
            }
            var evening = nextEvening.Value;
            // Keep a same-day alarm pending if Android delayed its delivery while the app was opened.
            if (previousReminderUtc > 0 && state.ConsumedMl < state.GoalMl)
            {
                var previous = DateTimeOffset.FromUnixTimeMilliseconds(previousReminderUtc).LocalDateTime;
                if (previous.ToString("HH:mm") == state.EveningReminderTime &&
                    EveningReminderPlan.IsDue(now, previous, state.LastEveningReminderDate))
                    evening = previous;
            }
            if (state.ConsumedMl >= state.GoalMl)
                ((NotificationManager?)context.GetSystemService(Context.NotificationService))?.Cancel(100);
            state.NextReminderUtc = new DateTimeOffset(evening).ToUnixTimeMilliseconds();
            state.ActiveReminderSchedule = [evening.ToString("HH:mm")];
            state.ActiveReminderSummary = $"Vecerna kontrola {evening:dd.MM HH:mm}. Pri splnenom cieli sa nezobrazi. Android moze cas posunut.";
            Schedule(context, alarms, state.NextReminderUtc);
            return;
        }
        var next = DaytimeReminderPlan.Next(DateTimeOffset.Now, state.StartTime, state.EndTime,
            state.RemindersPerDay, state.ConsumedMl >= state.GoalMl, previousReminderUtc, preservePending);
        if (!next.HasValue)
        {
            state.ActiveReminderSummary = "Nastav koniec rezimu neskor ako zaciatok v rovnakom dni.";
            return;
        }
        if (state.ConsumedMl >= state.GoalMl)
            ((NotificationManager?)context.GetSystemService(Context.NotificationService))?.Cancel(100);
        var localNext = next.Value.LocalDateTime;
        state.NextReminderUtc = next.Value.ToUnixTimeMilliseconds();
        state.ActiveReminderSchedule = [localNext.ToString("HH:mm")];
        state.ActiveReminderSummary = $"Dalsia kontrola {localNext:dd.MM HH:mm}. Po zapise vody sa odlozi; po splneni ciela az na dalsi den. Android moze cas posunut.";
        Schedule(context, alarms, state.NextReminderUtc);
    }

    private static void Schedule(Context context, AlarmManager alarms, long nextReminderUtc)
    {
        var pending = PendingIntent.GetBroadcast(context, 0,
            new Intent(context, typeof(ReminderReceiver)).SetAction(ReminderReceiver.ActionReminder),
            PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable);
        if (pending is not null)
            alarms.SetAndAllowWhileIdle(AlarmType.RtcWakeup, nextReminderUtc, pending);
    }
}

[BroadcastReceiver(Enabled = true, Exported = false)]
[IntentFilter(new[] { Intent.ActionBootCompleted, Intent.ActionMyPackageReplaced, Intent.ActionTimeChanged, Intent.ActionTimezoneChanged })]
public class RestoreRemindersReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context is null) return;
        var prefs = context.GetSharedPreferences(ReminderScheduler.Preferences, FileCreationMode.Private)!;
        try
        {
            AppStateStorage.Update(prefs, state =>
            {
                state.ResetForToday();
                ReminderScheduler.Refresh(context, state, preservePending:
                    intent?.Action != Intent.ActionTimeChanged && intent?.Action != Intent.ActionTimezoneChanged);
            });
        }
        catch (Exception ex) when (StorageRecovery.IsStorageError(ex))
        {
            global::Android.Util.Log.Error("DrinkWater", "Vodny plan sa nepodarilo obnovit: " + ex.GetType().Name);
        }
        CustomReminderScheduler.TryRefresh(context, preservePending: false);
    }
}
