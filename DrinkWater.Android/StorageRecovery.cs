using Android.App;
using Android.Content;
using Android.Widget;

namespace DrinkWater.Android;

public static class StorageRecovery
{
    public static bool IsStorageError(Exception ex) =>
        ex is IOException or InvalidDataException or System.Text.Json.JsonException or Java.Lang.Exception;

    public static void Show(Activity activity)
    {
        var layout = new LinearLayout(activity) { Orientation = Orientation.Vertical };
        var padding = (int)(20 * activity.Resources!.DisplayMetrics!.Density);
        layout.SetPadding(padding, padding, padding, padding);
        var selector = (RadioGroup)activity.LayoutInflater.Inflate(Resource.Layout.language_selector, layout, false)!;
        AppLanguage.BindSelector(selector, activity.Recreate);
        layout.AddView(selector);
        layout.AddView(new TextView(activity) { TextSize = 20,
            Text = activity.GetString(Resource.String.recovery_instructions) });
        var backup = new Button(activity) { Text = activity.GetString(Resource.String.recovery_export) };
        backup.Click += (_, _) => activity.StartActivity(new Intent(activity, typeof(BackupActivity)));
        layout.AddView(backup);
        var retry = new Button(activity) { Text = activity.GetString(Resource.String.recovery_retry) };
        retry.Click += (_, _) => activity.Recreate();
        layout.AddView(retry);
        var scroll = new ScrollView(activity);
        scroll.AddView(layout);
        activity.SetContentView(scroll);
        ScreenInsets.Apply(scroll);
    }
}
