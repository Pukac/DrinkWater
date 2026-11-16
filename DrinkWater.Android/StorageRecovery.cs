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
        layout.AddView(new TextView(activity) { TextSize = 20,
            Text = "Udaje nie su dostupne\n\nUlozene udaje sa nepodarilo bezpecne nacitat alebo ulozit. Bezne zapisovanie je pozastavene; poskodene data nenahradzame predvolenym stavom.\n\nNajprv si v Export a obnova dat uloz kopiu povodnych dat. Obsahuje aj osobne a zdravotne odpovede a nie je sifrovana. Potom mozes potvrdit obnovu z platnej JSON zalohy. Ak sa miestny dotaznik neda precitat, obnova ho nahradi predvolenymi odpovedami.\n\nPo obnove sa vrat a stlac Skusit nacitat znova. Bez platnej zalohy nevieme slubit automaticku opravu. Kopiu si ponechaj na pripadnu rucnu zachranu; data appky zatial nemaz." });
        var backup = new Button(activity) { Text = "Export a obnova dat" };
        backup.Click += (_, _) => activity.StartActivity(new Intent(activity, typeof(BackupActivity)));
        layout.AddView(backup);
        var retry = new Button(activity) { Text = "Skusit nacitat znova" };
        retry.Click += (_, _) => activity.Recreate();
        layout.AddView(retry);
        var scroll = new ScrollView(activity);
        scroll.AddView(layout);
        activity.SetContentView(scroll);
        ScreenInsets.Apply(scroll);
    }
}
