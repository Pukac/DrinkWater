using Android.App;
using Android.Content;
using Android.OS;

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

    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context is null || intent is null) return;
        try { Receive(context, intent); }
        catch (Exception ex) when (StorageRecovery.IsStorageError(ex))
        {
            global::Android.Util.Log.Error("DrinkWater", "Vodna pripomienka pozastavena: " + ex.GetType().Name);
            ((NotificationManager?)context.GetSystemService(Context.NotificationService))?.Cancel(100);
        }
    }

    private static void Receive(Context context, Intent intent)
    {
        var prefs = context.GetSharedPreferences(ReminderScheduler.Preferences, FileCreationMode.Private)!;
        if (intent.Action == ActionDrink)
        {
            var token = intent.GetStringExtra(TokenKey);
            if (AppStateStorage.Open(prefs).RecordNotificationDrink(token,
                state => ReminderScheduler.Refresh(context, state, preservePending: false)) is null) return;
            ((NotificationManager?)context.GetSystemService(Context.NotificationService))?.Cancel(100);
            global::Android.Widget.Toast.MakeText(context, "Zapisanych 250 ml.", global::Android.Widget.ToastLength.Short)?.Show();
            return;
        }
        if (intent.Action != ActionReminder) return;
        var show = false;
        var state = AppStateStorage.Update(prefs, current =>
        {
            var now = DateTime.Now;
            current.ResetForToday(localNow: now);
            var due = current.NextReminderUtc > 0 && DateTimeOffset.Now.ToUnixTimeMilliseconds() >= current.NextReminderUtc;
            var inWindow = TimeSpan.TryParse(current.StartTime, out var start) &&
                TimeSpan.TryParse(current.EndTime, out var end) && now.TimeOfDay >= start && now.TimeOfDay <= end;
            var eveningDueToday = current.EveningReminder && current.NextReminderUtc > 0 &&
                EveningReminderPlan.IsDue(now, DateTimeOffset.FromUnixTimeMilliseconds(current.NextReminderUtc).LocalDateTime,
                    current.LastEveningReminderDate);
            show = current.RemindersEnabled && due && (current.EveningReminder ? eveningDueToday : inWindow) &&
                current.ConsumedMl < current.GoalMl && ReminderScheduler.CanNotify(context);
            if (show && current.EveningReminder) current.LastEveningReminderDate = now.ToString("yyyy-MM-dd");
            ReminderScheduler.Refresh(context, current, preservePending: !due);
        });
        if (!show) return;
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
            ? $"Dnes mas zaznamenanych {state.ConsumedMl} ml z ciela {state.GoalMl} ml. Do ciela zostava {Math.Max(0, state.GoalMl - state.ConsumedMl)} ml."
            : $"Dnes mas zaznamenanych {state.ConsumedMl} ml z ciela {state.GoalMl} ml. Cas na kratku prestavku?";
        var manager = (NotificationManager?)context.GetSystemService(Context.NotificationService);
        if (OperatingSystem.IsAndroidVersionAtLeast(26))
            manager?.CreateNotificationChannel(new NotificationChannel(ChannelId, "DrinkWater pripomienky", NotificationImportance.Default));

#pragma warning disable CA1422 // API 24-25 need the pre-channel constructor; API 26+ uses a channel.
        var builder = OperatingSystem.IsAndroidVersionAtLeast(26)
            ? new Notification.Builder(context, ChannelId)
            : new Notification.Builder(context);
#pragma warning restore CA1422

        var notification = builder
            .SetContentTitle(state.EveningReminder ? "Vecerny prehlad pitia" : "Cas na vodu")
            .SetContentText(message)
            .SetSmallIcon(Resource.Drawable.ic_water_notification)
            .SetContentIntent(openPending)
            .SetAutoCancel(true)
            .AddAction(new Notification.Action.Builder(
                global::Android.Graphics.Drawables.Icon.CreateWithResource(context, Resource.Drawable.ic_water_notification),
                "Vypite 250 ml", drinkPending).Build())
            .Build();

        manager?.Notify(100, notification);
    }
}
