using Android.App;
using Android.Content;
using Android.OS;
using System.Globalization;

namespace DrinkWater.Android;

[BroadcastReceiver(Enabled = true, Exported = false)]
public class ReminderReceiver : BroadcastReceiver
{
    public const string ChannelId = "drinkwater.reminders";
    public const string ActionReminder = "drinkwater.action.REMINDER";
    public const string ExtraTime = "extra_time";
    public const string ExtraDoseMl = "extra_dose_ml";
    public const string ExtraMessage = "extra_message";
    public const string ActionDrink = "drinkwater.action.DRINK";
    private const string TokenKey = AppStateStore.DrinkTokenKey;
    internal static event Action<AppState>? StateChanged;

    public override async void OnReceive(Context? context, Intent? intent)
    {
        if (context is null || intent is null) return;
        using var app = AppLanguage.Wrap(context.ApplicationContext ?? context);
        var pending = GoAsync();
        try
        {
            if (await AppWork.Run(() => Receive(app, intent)))
                global::Android.Widget.Toast.MakeText(app, app.GetString(Resource.String.notification_logged), global::Android.Widget.ToastLength.Short)?.Show();
        }
        catch (Exception ex) when (StorageRecovery.IsStorageError(ex))
        {
            global::Android.Util.Log.Error("DrinkWater", "Water reminder paused: " + ex.GetType().Name);
            ((NotificationManager?)context.GetSystemService(Context.NotificationService))?.Cancel(100);
        }
        finally { pending?.Finish(); }
    }

    internal static void EnsureChannel(Context context)
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(26)) return;
        var manager = (NotificationManager?)context.GetSystemService(Context.NotificationService);
        using var channel = new NotificationChannel(ChannelId, context.GetString(Resource.String.notification_channel_name), NotificationImportance.High)
        {
            Description = context.GetString(Resource.String.notification_channel_details)
        };
        manager?.CreateNotificationChannel(channel);
    }

    private static bool Receive(Context context, Intent intent)
    {
        var prefs = context.GetSharedPreferences(ReminderScheduler.Preferences, FileCreationMode.Private)!;
        var instant = DateTimeOffset.Now;
        if (intent.Action == ActionDrink)
        {
            var token = intent.GetStringExtra(TokenKey);
            var recorded = AppStateStorage.Open(prefs).RecordNotificationDrink(token,
                state => ReminderScheduler.Plan(state, instant, state.RemindersEnabled && ReminderScheduler.CanNotify(context),
                    preservePending: false),
                instant.LocalDateTime, state => ReminderScheduler.TryApply(context, state));
            if (recorded is null) return false;
            StateChanged?.Invoke(recorded);
            ((NotificationManager?)context.GetSystemService(Context.NotificationService))?.Cancel(100);
            return true;
        }
        if (intent.Action != ActionReminder) return false;
        var show = false;
        var state = AppStateStorage.Open(prefs).Update(current =>
        {
            var now = instant.LocalDateTime;
            current.ResetForToday(localNow: now);
            var due = current.NextReminderUtc > 0 && instant.ToUnixTimeMilliseconds() >= current.NextReminderUtc;
            var inWindow = TimeSpan.TryParse(current.StartTime, out var start) &&
                TimeSpan.TryParse(current.EndTime, out var end) && now.TimeOfDay >= start && now.TimeOfDay <= end;
            var eveningDueToday = current.EveningReminder && current.NextReminderUtc > 0 &&
                EveningReminderPlan.IsDue(now, DateTimeOffset.FromUnixTimeMilliseconds(current.NextReminderUtc).LocalDateTime,
                    current.LastEveningReminderDate);
            var canNotify = current.RemindersEnabled && ReminderScheduler.CanNotify(context);
            show = current.RemindersEnabled && due && (current.EveningReminder ? eveningDueToday : inWindow) &&
                current.ConsumedMl < current.GoalMl && canNotify;
            if (show && current.EveningReminder)
                current.LastEveningReminderDate = now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            ReminderScheduler.Plan(current, instant, canNotify, preservePending: !due, preserveEveningPending: !due);
        }, committed => ReminderScheduler.TryApply(context, committed));
        StateChanged?.Invoke(state);
        if (!show) return false;
        var actionToken = Guid.NewGuid().ToString("N");
        prefs.Edit()!.PutString(TokenKey, actionToken)!.Apply();
        var drinkIntent = new Intent(context, typeof(ReminderReceiver))
            .SetAction(ActionDrink)
            .PutExtra(TokenKey, actionToken);
        var drinkPending = PendingIntent.GetBroadcast(context, 250, drinkIntent,
            PendingIntentFlags.CancelCurrent | PendingIntentFlags.Immutable);
        var openIntent = new Intent(context, typeof(MainActivity))
            .SetFlags(ActivityFlags.ClearTop | ActivityFlags.SingleTop);
        var openPending = PendingIntent.GetActivity(context, 100, openIntent,
            PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable);
        var message = state.EveningReminder
            ? string.Format(AppLanguage.SelectedCulture, context.GetString(Resource.String.notification_evening),
                state.ConsumedMl, state.GoalMl, Math.Max(0, state.GoalMl - state.ConsumedMl))
            : string.Format(AppLanguage.SelectedCulture, context.GetString(Resource.String.notification_day), state.ConsumedMl, state.GoalMl);
        var manager = (NotificationManager?)context.GetSystemService(Context.NotificationService);
        EnsureChannel(context);

#pragma warning disable CA1422 // API 24-25 need the pre-channel constructor; API 26+ uses a channel.
        var builder = OperatingSystem.IsAndroidVersionAtLeast(26)
            ? new Notification.Builder(context, ChannelId)
            : new Notification.Builder(context);
#pragma warning restore CA1422

        var notification = builder
            .SetContentTitle(context.GetString(state.EveningReminder ? Resource.String.notification_evening_title : Resource.String.notification_day_title))
            .SetContentText(message)
            .SetSmallIcon(Resource.Drawable.ic_water_notification)
            .SetContentIntent(openPending)
            .SetAutoCancel(true)
            .AddAction(new Notification.Action.Builder(
                global::Android.Graphics.Drawables.Icon.CreateWithResource(context, Resource.Drawable.ic_water_notification),
                context.GetString(Resource.String.notification_drink), drinkPending).Build())
            .Build();

        manager?.Notify(100, notification);
        return false;
    }
}
