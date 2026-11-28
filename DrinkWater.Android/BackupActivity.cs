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
    private readonly CancellationTokenSource _lifetime = new();
    private ProgressBar? _progress;
    private bool _busy;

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
        _progress = new ProgressBar(this) { Visibility = ViewStates.Gone };
        layout.AddView(_progress);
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
        if (_busy) return;
        var intent = new Intent(code == Import ? Intent.ActionOpenDocument : Intent.ActionCreateDocument);
        intent.AddCategory(Intent.CategoryOpenable);
        intent.SetType(mime);
        if (code != Import) intent.PutExtra(Intent.ExtraTitle,
            $"DrinkWater-{(code == Recovery ? "recovery-" : "")}{DateTime.Now:yyyy-MM-dd-HHmmss}.{extension}");
        try { StartActivityForResult(intent, code); }
        catch (ActivityNotFoundException) { ShowMessage("Vyber suborov nie je dostupny."); }
    }

    protected override async void OnActivityResult(int requestCode, Result resultCode, Intent? data)
    {
        base.OnActivityResult(requestCode, resultCode, data);
        if (resultCode != Result.Ok || data?.Data is not { } uri || _busy) return;
        if (requestCode is not (Import or Csv or Json or Recovery)) return;
        var context = ApplicationContext!;
        var cancellation = _lifetime.Token;
        SetBusy(true);
        try
        {
            if (requestCode == Import)
            {
                var backup = await Task.Run(() =>
                {
                    using var stream = context.ContentResolver?.OpenInputStream(uri) ?? throw new IOException();
                    return BackupFile.Read(stream, cancellation);
                }, cancellation);
                cancellation.ThrowIfCancellationRequested();
                var replaceDamagedState = await AppWork.Run(() =>
                {
                    try { OpenStore(context).Load(); return false; }
                    catch (InvalidDataException) { return true; }
                });
                if (!cancellation.IsCancellationRequested && !IsFinishing)
                    ConfirmRestore(backup, replaceDamagedState);
                return;
            }

            var (backupSnapshot, recoveryCopy) = await AppWork.Run(() => CaptureExport(context, requestCode));
            // The picker already created the destination. Complete the export across activity recreation.
            await Task.Run(() =>
            {
                var text = recoveryCopy ?? (requestCode == Json
                    ? BackupFile.Serialize(backupSnapshot!)
                    : backupSnapshot!.ToCsv());
                using var output = context.ContentResolver?.OpenOutputStream(uri, "wt") ?? throw new IOException();
                using var writer = new StreamWriter(output, new UTF8Encoding(true));
                writer.Write(text);
            });
            if (!cancellation.IsCancellationRequested)
                ShowMessage(requestCode == Recovery ? "Kopia povodnych dat ulozena. Nie je urcena na automaticku obnovu." : "Subor ulozeny.");
        }
        catch (System.OperationCanceledException) when (cancellation.IsCancellationRequested) { }
        catch (InvalidDataException ex)
        {
            ShowMessage("Subor sa nepodarilo spracovat. " + ex.Message);
        }
        catch (Exception ex) when (ex is IOException or JsonException or Java.Lang.Exception or InvalidOperationException)
        {
            ShowMessage("Subor sa nepodarilo spracovat. Skontroluj format a pristup k suboru.");
        }
        finally { if (!IsDestroyed) SetBusy(false); }
    }

    private static AppStateStore OpenStore(Context context) =>
        AppStateStorage.Open(context.GetSharedPreferences(ReminderScheduler.Preferences, FileCreationMode.Private)!);

    private static (WaterBackup? Backup, string? RecoveryCopy) CaptureExport(Context context, int requestCode)
    {
        var store = OpenStore(context);
        if (requestCode == Recovery) return (null, store.ExportRecoveryCopy());
        var state = store.Load();
        state.ResetForToday();
        var backup = WaterBackup.From(state);
        if (requestCode == Json) backup.CustomReminders = new CustomReminderStore(context).Load();
        return (backup, null);
    }

    private void ConfirmRestore(WaterBackup backup, bool replaceDamagedState)
    {
        var dialog = new AlertDialog.Builder(this);
        dialog.SetTitle("Obnovit zalohu?");
        dialog.SetMessage($"Zaloha obsahuje {backup.History.Count} dni, ciel {backup.GoalMl} ml a {backup.CustomReminders.Count} vlastnych pripomienok. Nahradi aktualnu historiu, rezim aj vlastne pripomienky. Vsetky pripomienky budu vypnute. " +
            (replaceDamagedState
                ? "POVODNE UDAJE SU POSKODENE. Miestny dotaznik sa neda bezpecne zachovat a bude nahradeny predvolenymi odpovedami. Pred potvrdenim odporucame zrusit obnovu a ulozit kopiu povodnych dat."
                : "Miestny dotaznik zostane zachovany. Najprv si mozes ulozit aktualnu zalohu."));
        dialog.SetNegativeButton("Zrusit", (_, _) => { });
        dialog.SetPositiveButton("Obnovit", async (_, _) => await RestoreAsync(backup, replaceDamagedState));
        dialog.Show();
    }

    private async Task RestoreAsync(WaterBackup backup, bool replaceDamagedState)
    {
        var context = ApplicationContext!;
        SetBusy(true);
        try
        {
            var alarmsSynced = await AppWork.Run(() =>
            {
                var state = OpenStore(context).Restore(backup, replaceDamagedState);
                var waterSynced = ReminderScheduler.TryApply(context, state);
                var customSynced = CustomReminderScheduler.TryRefresh(context);
                try { ((NotificationManager?)context.GetSystemService(NotificationService))?.CancelAll(); }
                catch (Java.Lang.Exception) { return false; }
                return waterSynced && customSynced;
            });
            ShowMessage(alarmsSynced ? "Historia a rezim obnovene. Pripomienky su vypnute."
                : "Historia a rezim obnovene. Systemove pripomienky sa nepodarilo aktualizovat.");
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or JsonException or Java.Lang.Exception)
        {
            ShowMessage("Obnovenie sa nepodarilo dokoncit.");
        }
        finally { if (!IsDestroyed) SetBusy(false); }
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        if (_progress is not null) _progress.Visibility = busy ? ViewStates.Visible : ViewStates.Gone;
    }

    protected override void OnDestroy()
    {
        _lifetime.Cancel();
        _lifetime.Dispose();
        base.OnDestroy();
    }

    private void ShowMessage(string message)
    {
        if (!IsDestroyed && !IsFinishing) Toast.MakeText(this, message, ToastLength.Long)?.Show();
    }
}
