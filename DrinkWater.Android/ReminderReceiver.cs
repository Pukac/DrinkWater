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
    internal static event Action<AppState>? StateChanged;

    public override async void OnReceive(Context? context, Intent? intent)
    {
        if (context is null || intent is null) return;
        var app = context.ApplicationContext ?? context;
        var pending = GoAsync();
        try
        {
            if (await AppWork.Run(() => Receive(app, intent)))
                global::Android.Widget.Toast.MakeText(app, "Zapisanych 250 ml.", global::Android.Widget.ToastLength.Short)?.Show();
        }
        catch (Exception ex) when (StorageRecovery.IsStorageError(ex))
        {
            global::Android.Util.Log.Error("DrinkWater", "Vodna pripomienka pozastavena: " + ex.GetType().Name);
            ((NotificationManager?)context.GetSystemService(Context.NotificationService))?.Cancel(100);
        }
        finally { pending?.Finish(); }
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
            if (show && current.EveningReminder) current.LastEveningReminderDate = now.ToString("yyyy-MM-dd");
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
        return false;
    }
}
