using Android.App;
using Android.Content;
using Android.OS;
using Android.Widget;
using Android.Views;
using System.Text;
using System.Text.Json;

namespace DrinkWater.Android;

[Activity(Label = "Export a zaloha", Exported = false, Theme = "@style/MainTheme")]
public class BackupActivity : Activity
{
    private const int Csv = 701, Json = 702, Import = 703, Recovery = 704;
    private ISharedPreferences Prefs => GetSharedPreferences(ReminderScheduler.Preferences, FileCreationMode.Private)!;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        var layout = new LinearLayout(this) { Orientation = Orientation.Vertical };
        var padding = (int)(20 * Resources!.DisplayMetrics!.Density);
        layout.SetPadding(padding, padding, padding, padding);
        layout.AddView(new TextView(this) {
            Text = "Tvoje data\n\nSystemove zalohovanie a prenos dat appky su vylucene. Pred odinstalovanim alebo zmenou telefonu si uloz JSON zalohu.\n\nCSV obsahuje denne sucty a jednotlive davky vody. JSON zaloha obsahuje historiu, manualny rezim a vlastne pripomienky vratane ich poznamok, bez zdravotneho dotaznika. Subory nie su sifrovane; vybrate ulozisko ich moze synchronizovat do cloudu. Poznamky mozu obsahovat citlive udaje.\n\nObnovenie nahradi historiu, rezim aj vlastne pripomienky. Platny miestny dotaznik sa zachova. Vsetky pripomienky potom zapni znova. Stara zaloha bez vlastnych pripomienok ich zoznam vymaze.",
            TextSize = 18
        });
        AddButton(layout, "Export historie CSV", () => Pick(Csv, "text/csv", "csv"));
        AddButton(layout, "Ulozit zalohu JSON", () => Pick(Json, "application/json", "json"));
        AddButton(layout, "Obnovit zalohu", () => Pick(Import, "application/json", "json"));
        layout.AddView(new TextView(this) { Text = "Pri chybe uloziska najprv uloz kopiu povodnych dat. Kopia obsahuje aj osobne a zdravotne odpovede, nie je sifrovana a moze byt poskodena. Nie je to bezna JSON zaloha a appka ju automaticky neobnovi." });
        AddButton(layout, "Ulozit kopiu povodnych dat (citlive)", () => Pick(Recovery, "application/json", "json"));
        AddButton(layout, "Spat", Finish);
        var scroll = new ScrollView(this);
        scroll.AddView(layout);
        SetContentView(scroll);
        ScreenInsets.Apply(scroll);
    }

    private void AddButton(LinearLayout layout, string label, Action action)
    {
        var button = new Button(this) { Text = label };
        button.Click += (_, _) => action();
        layout.AddView(button);
    }

    private void Pick(int code, string mime, string extension)
    {
        var intent = new Intent(code == Import ? Intent.ActionOpenDocument : Intent.ActionCreateDocument);
        intent.AddCategory(Intent.CategoryOpenable);
        intent.SetType(mime);
        if (code != Import) intent.PutExtra(Intent.ExtraTitle,
            $"DrinkWater-{(code == Recovery ? "recovery-" : "")}{DateTime.Now:yyyy-MM-dd-HHmmss}.{extension}");
        try { StartActivityForResult(intent, code); }
        catch (ActivityNotFoundException) { ShowMessage("Vyber suborov nie je dostupny."); }
    }

    protected override void OnActivityResult(int requestCode, Result resultCode, Intent? data)
    {
        base.OnActivityResult(requestCode, resultCode, data);
        if (resultCode != Result.Ok || data?.Data is null) return;
        try
        {
            if (requestCode == Import)
            {
                using var stream = ContentResolver!.OpenInputStream(data.Data) ?? throw new IOException();
                var backup = BackupFile.Read(stream);
                var replaceDamagedState = false;
                try { AppStateStorage.Load(Prefs); }
                catch (InvalidDataException) { replaceDamagedState = true; }
                var dialog = new AlertDialog.Builder(this);
                dialog.SetTitle("Obnovit zalohu?");
                dialog.SetMessage($"Zaloha obsahuje {backup.History.Count} dni, ciel {backup.GoalMl} ml a {backup.CustomReminders.Count} vlastnych pripomienok. Nahradi aktualnu historiu, rezim aj vlastne pripomienky. Vsetky pripomienky budu vypnute. " +
                    (replaceDamagedState
                        ? "POVODNE UDAJE SU POSKODENE. Miestny dotaznik sa neda bezpecne zachovat a bude nahradeny predvolenymi odpovedami. Pred potvrdenim odporucame zrusit obnovu a ulozit kopiu povodnych dat."
                        : "Miestny dotaznik zostane zachovany. Najprv si mozes ulozit aktualnu zalohu."));
                dialog.SetNegativeButton("Zrusit", (_, _) => { });
                dialog.SetPositiveButton("Obnovit", (_, _) => Restore(backup, replaceDamagedState));
                dialog.Show();
                return;
            }
            if (requestCode != Csv && requestCode != Json && requestCode != Recovery) return;
            string text;
            if (requestCode == Recovery) text = AppStateStorage.Open(Prefs).ExportRecoveryCopy();
            else
            {
                var state = AppStateStorage.Load(Prefs);
                state.ResetForToday();
                var backupOut = WaterBackup.From(state);
                if (requestCode == Json) backupOut.CustomReminders = new CustomReminderStore(this).Load();
                text = requestCode == Json ? BackupFile.Serialize(backupOut) : backupOut.ToCsv();
            }
            using var output = ContentResolver!.OpenOutputStream(data.Data, "wt") ?? throw new IOException();
            using (var writer = new StreamWriter(output, new UTF8Encoding(true))) writer.Write(text);
            ShowMessage(requestCode == Recovery ? "Kopia povodnych dat ulozena. Nie je urcena na automaticku obnovu." : "Subor ulozeny.");
        }
        catch (InvalidDataException ex)
        {
            ShowMessage("Subor sa nepodarilo spracovat. " + ex.Message);
        }
        catch (Exception ex) when (ex is IOException or JsonException or Java.Lang.Exception or InvalidOperationException)
        {
            ShowMessage("Subor sa nepodarilo spracovat. Skontroluj format a pristup k suboru.");
        }
    }

    private void Restore(WaterBackup backup, bool replaceDamagedState)
    {
        try
        {
            var state = AppStateStorage.Open(Prefs).Restore(backup, replaceDamagedState);
            ReminderScheduler.Refresh(this, state);
            CustomReminderScheduler.Refresh(this);
            // All app notifications belong to the replaced collections. Do not depend
            // on parsing a possibly damaged old reminder list just to dismiss them.
            ((NotificationManager?)GetSystemService(NotificationService))?.CancelAll();
            ShowMessage("Historia a rezim obnovene. Pripomienky su vypnute.");
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or JsonException or Java.Lang.Exception)
        {
            ShowMessage("Obnovenie sa nepodarilo dokoncit.");
        }
    }

    private void ShowMessage(string message) => Toast.MakeText(this, message, ToastLength.Long)?.Show();
}
