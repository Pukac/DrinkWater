using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Widget;
using Android.Views;
using System.Text.Json;

namespace DrinkWater.Android;

[Activity(Label = "Moje pripomienky", Exported = false, Theme = "@style/MainTheme")]
public sealed class CustomRemindersActivity : Activity
{
    private static readonly DayOfWeek[] Week = [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday];
    private static readonly string[] DayNames = ["Po", "Ut", "St", "Stv", "Pi", "So", "Ne"];
    private LinearLayout _list = null!;
    private Func<Bundle>? _captureDraft;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        _list = new LinearLayout(this) { Orientation = Orientation.Vertical };
        var padding = (int)(20 * Resources!.DisplayMetrics!.Density);
        _list.SetPadding(padding, padding, padding, padding);
        var scroll = new ScrollView(this);
        scroll.AddView(_list);
        SetContentView(scroll);
        ScreenInsets.Apply(scroll);
        if (savedInstanceState?.GetBundle("reminder_draft") is { } draft)
        {
            var reminder = new CustomReminder
            {
                Id = draft.GetString("id")!,
                Enabled = draft.GetBoolean("enabled"),
                Title = draft.GetString("title") ?? "",
                Note = draft.GetString("note") ?? "",
                Days = (draft.GetIntArray("days") ?? []).Select(day => (DayOfWeek)day).ToList()
            };
            Edit(reminder, draft.GetString("times"));
        }
    }

    protected override void OnSaveInstanceState(Bundle outState)
    {
        if (_captureDraft?.Invoke() is { } draft)
        {
            using (draft) outState.PutBundle("reminder_draft", draft);
        }
        base.OnSaveInstanceState(outState);
    }

    protected override async void OnResume()
    {
        base.OnResume();
        await RefreshAndRenderAsync();
    }

    private void Guard(Action action)
    {
        try { action(); }
        catch (Exception ex) when (ex is IOException or InvalidDataException or JsonException or Java.Lang.Exception)
        {
            Toast.MakeText(this, ex is InvalidDataException ? ex.Message : "Operacia sa nepodarila. Skus ju zopakovat.", ToastLength.Long)?.Show();
        }
    }

    private async Task RefreshAndRenderAsync()
    {
        var context = ApplicationContext!;
        await RunAndRenderAsync(() => CustomReminderScheduler.TryRefresh(context));
    }

    private async Task RunAndRenderAsync(Action change)
    {
        var store = new CustomReminderStore(ApplicationContext!);
        try
        {
            var reminders = await AppWork.Run(() =>
            {
                change();
                return store.Load();
            });
            if (!IsFinishing && !IsDestroyed) Render(reminders);
        }
        catch (Exception ex) when (StorageRecovery.IsStorageError(ex))
        {
            if (!IsFinishing && !IsDestroyed)
                Toast.MakeText(this, ex is InvalidDataException ? ex.Message : "Operacia sa nepodarila. Skus ju zopakovat.", ToastLength.Long)?.Show();
        }
    }

    private void Render(List<CustomReminder> reminders)
    {
        _list.RemoveAllViews();
        _list.AddView(new TextView(this) { Text = "Moje pripomienky", TextSize = 26 });
        _list.AddView(new TextView(this) { Text = "Vlastne upozornenia funguju nezavisle od pitneho rezimu. Android ich moze oneskorit; nejde o presny budik.\n" });
        if (!ReminderScheduler.CanNotify(this))
        {
            _list.AddView(new TextView(this) { Text = "Upozornenia su v telefone zablokovane." });
            Button(_list, "Povolit upozornenia", EnableNotifications);
        }
        Button(_list, "Pridat pripomienku", () => Edit(new CustomReminder { Days = Week.ToList(), Times = ["08:00"] }));
        if (reminders.Count == 0) _list.AddView(new TextView(this) { Text = "Zatial nemas ziadne vlastne pripomienky." });
        foreach (var reminder in reminders)
        {
            var next = CustomReminderPlan.Next(reminder, DateTimeOffset.Now);
            var enabled = new CheckBox(this) { Text = reminder.Title, Checked = reminder.Enabled };
            _list.AddView(enabled);
            _list.AddView(new TextView(this) { Text = string.Join(", ", reminder.Times) + " | " +
                string.Join(", ", Week.Select((day, index) => reminder.Days.Contains(day) ? DayNames[index] : null).Where(d => d is not null)) +
                (string.IsNullOrWhiteSpace(reminder.Note) ? "" : "\n" + reminder.Note) +
                (next.HasValue ? $"\nDalsi termin: {next:dd.MM HH:mm}" : "\nVypnuta") });
            enabled.CheckedChange += async (_, args) => await UpdateAsync(current =>
            {
                var found = current.FirstOrDefault(r => r.Id == reminder.Id);
                if (found is not null) found.Enabled = args.IsChecked;
                return current;
            });
            Button(_list, "Upravit: " + reminder.Title, () => Edit(reminder));
            Button(_list, "Odstranit: " + reminder.Title, () => new AlertDialog.Builder(this).SetTitle("Odstranit pripomienku?")!
                .SetMessage(reminder.Title)!.SetNegativeButton("Zrusit", (_, _) => { })!
                .SetPositiveButton("Odstranit", async (_, _) => await UpdateAsync(current =>
                {
                    current.RemoveAll(r => r.Id == reminder.Id);
                    return current;
                }, reminder.Id))!.Show());
        }
        Button(_list, "Spat", Finish);
    }

    private Task UpdateAsync(Func<List<CustomReminder>, List<CustomReminder>> edit, string? removedId = null)
    {
        var context = ApplicationContext!;
        var store = new CustomReminderStore(context);
        return RunAndRenderAsync(() =>
        {
            store.Save(edit(store.Load()));
            if (removedId is not null)
                ((NotificationManager?)context.GetSystemService(NotificationService))?.Cancel(removedId, 0);
            CustomReminderScheduler.Refresh(context);
        });
    }

    private void Edit(CustomReminder reminder, string? draftTimes = null)
    {
        var form = new LinearLayout(this) { Orientation = Orientation.Vertical };
        var padding = (int)(16 * Resources!.DisplayMetrics!.Density);
        form.SetPadding(padding, padding, padding, padding);
        var title = new EditText(this) { Hint = "Nazov (napr. Vitamin D)", Text = reminder.Title };
        var note = new EditText(this) { Hint = "Poznamka (nepovinna)", Text = reminder.Note };
        var times = new EditText(this) { Hint = "Casy: 08:00, 20:00", Text = draftTimes ?? string.Join(", ", reminder.Times) };
        title.SetFilters([new global::Android.Text.InputFilterLengthFilter(100)]);
        note.SetFilters([new global::Android.Text.InputFilterLengthFilter(500)]);
        times.SetFilters([new global::Android.Text.InputFilterLengthFilter(200)]);
        AddLabelledField(form, title, "Nazov pripomienky");
        AddLabelledField(form, note, "Poznamka (nepovinna)");
        AddLabelledField(form, times, "Casy HH:mm oddelene ciarkou (najviac 16)");
        var days = Week.Select((day, index) => new CheckBox(this) { Text = DayNames[index], Checked = reminder.Days.Contains(day) }).ToArray();
        foreach (var day in days) form.AddView(day);
        var error = new TextView(this) { AccessibilityLiveRegion = AccessibilityLiveRegion.Polite };
        form.AddView(error);
        var scroll = new ScrollView(this);
        scroll.AddView(form);
        var dialog = new AlertDialog.Builder(this).SetTitle("Pripomienka")!.SetView(scroll)!
            .SetNegativeButton("Zrusit", (_, _) => { })!.Create()!;
        var save = new Button(this) { Text = "Ulozit" };
        form.AddView(save);
        save.Click += async (_, _) =>
        {
            var updated = new CustomReminder
            {
                Id = reminder.Id, Title = title.Text?.Trim() ?? "", Note = note.Text?.Trim() ?? "", Enabled = reminder.Enabled,
                Times = (times.Text ?? "").Split(',').Select(t => t.Trim()).OrderBy(t => t, StringComparer.Ordinal).ToList(),
                Days = Week.Where((_, index) => days[index].Checked).ToList()
            };
            save.Enabled = false;
            try
            {
                var app = ApplicationContext!;
                var store = new CustomReminderStore(app);
                var reminders = await AppWork.Run(() =>
                {
                    if (!CustomReminder.TryUpdateList(store.Load(), updated, out var next, out var message))
                        throw new InvalidDataException(message);
                    store.Save(next);
                    CustomReminderScheduler.TryRefresh(app);
                    return next;
                });
                if (!IsFinishing && !IsDestroyed)
                {
                    dialog.Dismiss();
                    Render(reminders);
                }
            }
            catch (Exception ex) when (StorageRecovery.IsStorageError(ex))
            {
                if (!IsFinishing && !IsDestroyed)
                {
                    error.Text = ex is InvalidDataException ? ex.Message : "Pripomienku sa nepodarilo ulozit.";
                    save.Enabled = true;
                }
            }
        };
        _captureDraft = () =>
        {
            var draft = new Bundle();
            draft.PutString("id", reminder.Id);
            draft.PutBoolean("enabled", reminder.Enabled);
            draft.PutString("title", title.Text);
            draft.PutString("note", note.Text);
            draft.PutString("times", times.Text);
            draft.PutIntArray("days", Week.Where((_, index) => days[index].Checked).Select(day => (int)day).ToArray());
            return draft;
        };
        dialog.DismissEvent += (_, _) => _captureDraft = null;
        dialog.Show();
    }

    private void EnableNotifications()
    {
        if (OperatingSystem.IsAndroidVersionAtLeast(33) && CheckSelfPermission("android.permission.POST_NOTIFICATIONS") != Permission.Granted)
            RequestPermissions(["android.permission.POST_NOTIFICATIONS"], 2001);
        else
            StartActivity(new Intent("android.settings.APP_NOTIFICATION_SETTINGS").PutExtra("android.provider.extra.APP_PACKAGE", PackageName));
    }

    private void AddLabelledField(LinearLayout form, EditText field, string text)
    {
        field.Id = View.GenerateViewId();
        form.AddView(new TextView(this) { Text = text, LabelFor = field.Id });
        form.AddView(field);
    }

    public override async void OnRequestPermissionsResult(int requestCode, string[] permissions, Permission[] grantResults)
    {
        base.OnRequestPermissionsResult(requestCode, permissions, grantResults);
        if (requestCode != 2001) return;
        await RefreshAndRenderAsync();
    }

    private void Button(LinearLayout parent, string text, Action action)
    {
        var button = new Button(this) { Text = text };
        button.Click += (_, _) => Guard(action);
        parent.AddView(button);
    }
}
