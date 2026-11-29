using Android.App;
using Android.Content;
using Android.OS;
using Android.Widget;
using Android.Views;
using System.Text;
using System.Text.Json;

namespace DrinkWater.Android;

[Activity(Label = "@string/backup_title", Exported = false, Theme = "@style/MainTheme")]
public class BackupActivity : LocalizedActivity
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
            Text = GetString(Resource.String.backup_intro),
            TextSize = 18
        });
        AddButton(layout, GetString(Resource.String.backup_csv), () => Pick(Csv, "text/csv", "csv"));
        AddButton(layout, GetString(Resource.String.backup_json), () => Pick(Json, "application/json", "json"));
        AddButton(layout, GetString(Resource.String.backup_restore), () => Pick(Import, "application/json", "json"));
        layout.AddView(new TextView(this) { Text = GetString(Resource.String.backup_copy_info) });
        AddButton(layout, GetString(Resource.String.backup_copy), () => Pick(Recovery, "application/json", "json"));
        _progress = new ProgressBar(this) { Visibility = ViewStates.Gone };
        layout.AddView(_progress);
        AddButton(layout, GetString(Resource.String.action_back), Finish);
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
        catch (ActivityNotFoundException) { ShowMessage(GetString(Resource.String.backup_no_picker)); }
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
                ShowMessage(requestCode == Recovery ? GetString(Resource.String.backup_copy_saved) : GetString(Resource.String.backup_saved));
        }
        catch (System.OperationCanceledException) when (cancellation.IsCancellationRequested) { }
        catch (InvalidDataException ex)
        {
            ShowMessage(FormatText(Resource.String.backup_file_error, ex.Message));
        }
        catch (Exception ex) when (ex is IOException or JsonException or Java.Lang.Exception or InvalidOperationException)
        {
            ShowMessage(GetString(Resource.String.backup_process_failed));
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
        dialog.SetTitle(GetString(Resource.String.backup_restore_confirm));
        dialog.SetMessage(FormatText(Resource.String.backup_restore_summary, backup.History.Count, backup.GoalMl, backup.CustomReminders.Count) + " " +
            (replaceDamagedState
                ? GetString(Resource.String.backup_restore_damaged)
                : GetString(Resource.String.backup_restore_intact)));
        dialog.SetNegativeButton(GetString(Resource.String.action_cancel), (_, _) => { });
        dialog.SetPositiveButton(GetString(Resource.String.action_restore), async (_, _) => await RestoreAsync(backup, replaceDamagedState));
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
            ShowMessage(alarmsSynced ? GetString(Resource.String.backup_restored)
                : GetString(Resource.String.backup_restore_schedule_failed));
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or JsonException or Java.Lang.Exception)
        {
            ShowMessage(GetString(Resource.String.backup_restore_failed));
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
