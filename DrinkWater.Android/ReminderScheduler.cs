using Android.App;
using Android.Content;
using Android.Content.PM;
using System.Globalization;

namespace DrinkWater.Android;

public static class ReminderScheduler
{
    public const string Preferences = "drinkwater.preferences";
    public static bool CanNotify(Context context) =>
        (!OperatingSystem.IsAndroidVersionAtLeast(33) ||
         context.CheckSelfPermission("android.permission.POST_NOTIFICATIONS") == Permission.Granted) &&
        ((NotificationManager?)context.GetSystemService(Context.NotificationService))?.AreNotificationsEnabled() == true;

    internal static (AppState State, bool AlarmSynced) Update(Context context,
        Action<AppState, DateTime>? change = null, bool preservePending = true, bool preserveEveningPending = true)
    {
        var alarmSynced = false;
        var now = DateTimeOffset.Now;
        var prefs = context.GetSharedPreferences(Preferences, FileCreationMode.Private)!;
        var state = AppStateStorage.Open(prefs).Update(current =>
        {
            current.ResetForToday(localNow: now.LocalDateTime);
            change?.Invoke(current, now.LocalDateTime);
            Plan(current, now, current.RemindersEnabled && CanNotify(context), preservePending, preserveEveningPending);
        }, committed => alarmSynced = TryApply(context, committed));
        return (state, alarmSynced);
    }

    internal static void Plan(AppState state, DateTimeOffset instant, bool canNotify, bool preservePending,
        bool preserveEveningPending = true)
    {
        var previousReminderUtc = state.NextReminderUtc;
        state.ActiveReminderSchedule = [];
        state.NextReminderUtc = 0;
        state.ActiveReminderSummary = string.Empty; // Older versions persisted a display string here.
        if (!state.RemindersEnabled || !canNotify) return;
        var now = instant.LocalDateTime;
        if (state.EveningReminder)
        {
            DateTime? pending = preserveEveningPending && previousReminderUtc > 0
                ? DateTimeOffset.FromUnixTimeMilliseconds(previousReminderUtc).LocalDateTime : null;
            var nextEvening = EveningReminderPlan.Next(now, state.EveningReminderTime,
                state.ConsumedMl >= state.GoalMl, state.LastEveningReminderDate, pending);
            if (nextEvening is null) return;
            var evening = nextEvening.Value;
            state.NextReminderUtc = new DateTimeOffset(evening).ToUnixTimeMilliseconds();
            state.ActiveReminderSchedule = [evening.ToString("HH:mm", CultureInfo.InvariantCulture)];
            return;
        }
        var next = DaytimeReminderPlan.Next(instant, state.StartTime, state.EndTime,
            state.RemindersPerDay, state.ConsumedMl >= state.GoalMl, previousReminderUtc, preservePending);
        if (!next.HasValue) return;
        var localNext = next.Value.LocalDateTime;
        state.NextReminderUtc = next.Value.ToUnixTimeMilliseconds();
        state.ActiveReminderSchedule = [localNext.ToString("HH:mm", CultureInfo.InvariantCulture)];
    }

    internal static string GetSummary(Context context, AppState state)
    {
        if (!state.RemindersEnabled) return context.GetString(Resource.String.reminder_disabled);
        if (!CanNotify(context)) return context.GetString(Resource.String.reminder_allow_notifications);
        if (state.NextReminderUtc <= 0)
            return context.GetString(state.EveningReminder ? Resource.String.reminder_set_evening : Resource.String.reminder_set_day);
        var next = DateTimeOffset.FromUnixTimeMilliseconds(state.NextReminderUtc).LocalDateTime;
        var resource = state.EveningReminder ? Resource.String.reminder_evening_summary : Resource.String.reminder_day_summary;
        return string.Format(AppLanguage.SelectedCulture, context.GetString(resource), next);
    }

    internal static bool TryApply(Context context, AppState state)
    {
        try
        {
            var alarms = (AlarmManager?)context.GetSystemService(Context.AlarmService)
                ?? throw new InvalidOperationException("Alarm service is unavailable.");
            using var intent = new Intent(context, typeof(ReminderReceiver)).SetAction(ReminderReceiver.ActionReminder);
            var shouldSchedule = state.NextReminderUtc > 0;
            // Remove the superseded multi-alarm schedule. Scheduling the current identity replaces its old term.
            for (var i = shouldSchedule ? 1 : 0; i < 16; i++)
            {
                using var old = PendingIntent.GetBroadcast(context, i, intent,
                    PendingIntentFlags.NoCreate | PendingIntentFlags.Immutable);
                if (old is null) continue;
                alarms.Cancel(old);
                old.Cancel();
            }
            if (shouldSchedule)
            {
                using var pending = PendingIntent.GetBroadcast(context, 0, intent,
                    PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable)
                    ?? throw new InvalidOperationException("Alarm intent is unavailable.");
                alarms.SetAndAllowWhileIdle(AlarmType.RtcWakeup, state.NextReminderUtc, pending);
            }
            if (!shouldSchedule || state.ConsumedMl >= state.GoalMl)
                ((NotificationManager?)context.GetSystemService(Context.NotificationService))?.Cancel(100);
            return true;
        }
        catch (Exception ex) when (ex is Java.Lang.Exception or InvalidOperationException)
        {
            global::Android.Util.Log.Error("DrinkWater", "Could not apply the water reminder schedule: " + ex.GetType().Name);
            return false;
        }
    }
}

[BroadcastReceiver(Enabled = true, Exported = false)]
[IntentFilter(new[] { Intent.ActionBootCompleted, Intent.ActionMyPackageReplaced, Intent.ActionTimeChanged, Intent.ActionTimezoneChanged })]
public class RestoreRemindersReceiver : BroadcastReceiver
{
    public override async void OnReceive(Context? context, Intent? intent)
    {
        if (context is null) return;
        var app = context.ApplicationContext ?? context;
        var preservePending = intent?.Action != Intent.ActionTimeChanged && intent?.Action != Intent.ActionTimezoneChanged;
        var pending = GoAsync();
        try
        {
            await AppWork.Run(() =>
            {
                try { ReminderScheduler.Update(app, preservePending: preservePending, preserveEveningPending: preservePending); }
                catch (Exception ex) when (StorageRecovery.IsStorageError(ex))
                {
                    global::Android.Util.Log.Error("DrinkWater", "Could not restore the water reminder schedule: " + ex.GetType().Name);
                }
                CustomReminderScheduler.TryRefresh(app, preservePending: false);
            });
        }
        finally
        {
            pending?.Finish();
        }
    }
}
