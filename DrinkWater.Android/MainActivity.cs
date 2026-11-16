using Android;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Views;
using Android.Widget;

namespace DrinkWater.Android;

[Activity(Label = "@string/app_name", MainLauncher = true, Exported = true, Theme = "@style/MainTheme")]
public class MainActivity : Activity
{
    private const string PreferencesName = "drinkwater.preferences";
    private const int NotificationPermissionRequestCode = 1107;

    private ISharedPreferences? _preferences;
    private AppState _state = AppState.CreateDefault();
    private bool _storageUnavailable;
    private enum MainPage { Today, History, Profile, Settings }
    private MainPage _selectedPage;

    private TextView? _consumedText;
    private TextView? _goalText;
    private TextView? _nextReminderText;
    private TextView? _progressText;
    private TextView? _recommendedGoalText;
    private TextView? _recommendedScheduleText;
    private TextView? _elementProfileText;
    private TextView? _notesText;
    private TextView? _breakdownText;
    private TextView? _safetyText;
    private TextView? _scheduleText;
    private TextView? _stats7DayText;
    private TextView? _stats30DayText;
    private TextView? _historyPreviewText;
    private TextView? _chart7DayText;
    private TextView? _chart30DayText;
    private TextView? _streakTrendText;
    private TextView? _dayPartText;
    private TextView? _reminderStrategyText;
    private ProgressBar? _progressBar;
    private Button? _openInsightsButton;

    private EditText? _manualGoalInput;
    private EditText? _manualRemindersInput;
    private EditText? _manualStartInput;
    private EditText? _manualEndInput;
    private Spinner? _reminderModeSpinner;
    private EditText? _eveningTimeInput;
    private EditText? _nameInput;
    private EditText? _birthDateInput;
    private EditText? _weightInput;
    private EditText? _heightInput;
    private EditText? _workoutMinutesInput;
    private EditText? _coffeeCupsInput;
    private EditText? _alcoholServingsInput;
    private Spinner? _sexSpinner;
    private Spinner? _activitySpinner;
    private Spinner? _climateSpinner;
    private Spinner? _sweatSpinner;
    private Spinner? _bodySignalSpinner;
    private Spinner? _doshaSpinner;
    private CheckBox? _pregnancyCheckbox;
    private CheckBox? _kidneyCheckbox;
    private CheckBox? _heartCheckbox;
    private CheckBox? _fluidRestrictionCheckbox;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        SetContentView(Resource.Layout.activity_main);
        ScreenInsets.Apply(FindViewById(Resource.Id.mainRoot)!);
        AdaptSummaryLayout();
        AdaptNavigationLayout();

        _preferences = GetSharedPreferences(PreferencesName, FileCreationMode.Private)!;

        BindViews();
        CreateNotificationChannel();
        WireEvents();
        FindViewById<Button>(Resource.Id.openGuideButton)!.Click += (_, _) => StartActivity(typeof(GuideActivity));
        FindViewById<Button>(Resource.Id.openBackupButton)!.Click += (_, _) => StartActivity(typeof(BackupActivity));
        FindViewById<Button>(Resource.Id.openCustomRemindersButton)!.Click += (_, _) => StartActivity(typeof(CustomRemindersActivity));
        FindViewById<Button>(Resource.Id.notificationSettingsButton)!.Click += (_, _) =>
        {
            var intent = OperatingSystem.IsAndroidVersionAtLeast(26)
                ? new Intent("android.settings.APP_NOTIFICATION_SETTINGS").PutExtra("android.provider.extra.APP_PACKAGE", PackageName)
                : new Intent("android.settings.APPLICATION_DETAILS_SETTINGS", global::Android.Net.Uri.Parse("package:" + PackageName));
            try { StartActivity(intent); }
            catch (ActivityNotFoundException) { Toast.MakeText(this, "Otvor nastavenia aplikacie v telefone.", ToastLength.Long)?.Show(); }
        };
        if (PersistAndRender())
        {
            HydrateInputs();
            foreach (var id in new[] { Resource.Id.navToday, Resource.Id.navHistory, Resource.Id.navProfile, Resource.Id.navSettings })
                FindViewById<RadioButton>(id)!.Click += (sender, _) => SelectPage(((View)sender!).Id);
            var savedPage = (MainPage)(savedInstanceState?.GetInt("selected_page", 0) ?? 0);
            SelectPage(savedPage switch {
                MainPage.History => Resource.Id.navHistory,
                MainPage.Profile => Resource.Id.navProfile,
                MainPage.Settings => Resource.Id.navSettings,
                _ => Resource.Id.navToday
            });
        }
    }

    protected override void OnSaveInstanceState(Bundle outState)
    {
        outState.PutInt("selected_page", (int)_selectedPage);
        base.OnSaveInstanceState(outState);
    }

    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        if (!_storageUnavailable) SelectPage(Resource.Id.navToday);
    }

    private void SelectPage(int checkedId)
    {
        if (_storageUnavailable) return;
        var pages = new[] {
            (Button: Resource.Id.navToday, Content: Resource.Id.todayPage, Page: MainPage.Today, Title: "Dnes"),
            (Button: Resource.Id.navHistory, Content: Resource.Id.historyPage, Page: MainPage.History, Title: "História"),
            (Button: Resource.Id.navProfile, Content: Resource.Id.profilePage, Page: MainPage.Profile, Title: "Profil"),
            (Button: Resource.Id.navSettings, Content: Resource.Id.settingsPage, Page: MainPage.Settings, Title: "Nastavenia")
        };
        if (!pages.Any(page => page.Button == checkedId)) return;
        ScrollView? selectedContent = null;
        foreach (var page in pages)
        {
            var selected = page.Button == checkedId;
            FindViewById<RadioButton>(page.Button)!.Checked = selected;
            FindViewById(page.Content)!.Visibility = selected ? ViewStates.Visible : ViewStates.Gone;
            if (!selected) continue;
            selectedContent = FindViewById<ScrollView>(page.Content)!;
            _selectedPage = page.Page;
            FindViewById<TextView>(Resource.Id.pageTitle)!.Text = page.Title;
        }
        var root = FindViewById(Resource.Id.mainRoot)!;
        ((global::Android.Views.InputMethods.InputMethodManager?)GetSystemService(InputMethodService))?
            .HideSoftInputFromWindow(root.WindowToken, global::Android.Views.InputMethods.HideSoftInputFlags.None);
        selectedContent!.RequestFocus();
        selectedContent.Post(() => selectedContent.ScrollTo(0, 0));
        // Refresh displayed records, while keeping unsaved fields in other tabs intact.
        PersistAndRender();
    }

    public override void OnRequestPermissionsResult(int requestCode, string[] permissions, Permission[] grantResults)
    {
        base.OnRequestPermissionsResult(requestCode, permissions, grantResults);

        if (requestCode == NotificationPermissionRequestCode)
        {
            var granted = grantResults.Length > 0 && grantResults[0] == Permission.Granted;
            CustomReminderScheduler.TryRefresh(this);
            PersistAndRender();
            Toast.MakeText(this, granted ? "Upozornenia povolene." : "Upozornenia neboli povolene.", ToastLength.Short)?.Show();
        }
    }

    protected override void OnResume()
    {
        base.OnResume();
        if (_preferences is null || _consumedText is null) return;
        // Recovery is retried explicitly, including after returning from BackupActivity.
        // Automatic recreation here would loop when reads work but every commit fails.
        if (_storageUnavailable) return;
        CustomReminderScheduler.TryRefresh(this);
        if (PersistAndRender()) HydrateInputs();
    }

    private void BindViews()
    {
        _consumedText = FindViewById<TextView>(Resource.Id.consumedText);
        _goalText = FindViewById<TextView>(Resource.Id.goalText);
        _nextReminderText = FindViewById<TextView>(Resource.Id.nextReminderText);
        _progressText = FindViewById<TextView>(Resource.Id.progressText);
        _recommendedGoalText = FindViewById<TextView>(Resource.Id.recommendedGoalText);
        _recommendedScheduleText = FindViewById<TextView>(Resource.Id.recommendedScheduleText);
        _elementProfileText = FindViewById<TextView>(Resource.Id.elementProfileText);
        _notesText = FindViewById<TextView>(Resource.Id.notesText);
        _breakdownText = FindViewById<TextView>(Resource.Id.breakdownText);
        _safetyText = FindViewById<TextView>(Resource.Id.safetyText);
        _scheduleText = FindViewById<TextView>(Resource.Id.scheduleText);
        _stats7DayText = FindViewById<TextView>(Resource.Id.stats7DayText);
        _stats30DayText = FindViewById<TextView>(Resource.Id.stats30DayText);
        _historyPreviewText = FindViewById<TextView>(Resource.Id.historyPreviewText);
        _chart7DayText = FindViewById<TextView>(Resource.Id.chart7DayText);
        _chart30DayText = FindViewById<TextView>(Resource.Id.chart30DayText);
        _chart7DayText!.ImportantForAccessibility = ImportantForAccessibility.No;
        _chart30DayText!.ImportantForAccessibility = ImportantForAccessibility.No;
        _streakTrendText = FindViewById<TextView>(Resource.Id.streakTrendText);
        _dayPartText = FindViewById<TextView>(Resource.Id.dayPartText);
        _reminderStrategyText = FindViewById<TextView>(Resource.Id.reminderStrategyText);
        _progressBar = FindViewById<ProgressBar>(Resource.Id.progressBar);
        _openInsightsButton = FindViewById<Button>(Resource.Id.openInsightsButton);

        _manualGoalInput = FindViewById<EditText>(Resource.Id.manualGoalInput);
        _manualRemindersInput = FindViewById<EditText>(Resource.Id.manualRemindersInput);
        _manualStartInput = FindViewById<EditText>(Resource.Id.manualStartInput);
        _manualEndInput = FindViewById<EditText>(Resource.Id.manualEndInput);
        _reminderModeSpinner = FindViewById<Spinner>(Resource.Id.reminderModeSpinner);
        _eveningTimeInput = FindViewById<EditText>(Resource.Id.eveningTimeInput);
        SetSpinnerItems(_reminderModeSpinner, "Pripominat kazdy pohar", "Raz denne vecer", "Vypnute");
        _nameInput = FindViewById<EditText>(Resource.Id.nameInput);
        _birthDateInput = FindViewById<EditText>(Resource.Id.birthDateInput);
        _weightInput = FindViewById<EditText>(Resource.Id.weightInput);
        _heightInput = FindViewById<EditText>(Resource.Id.heightInput);
        _workoutMinutesInput = FindViewById<EditText>(Resource.Id.workoutMinutesInput);
        _coffeeCupsInput = FindViewById<EditText>(Resource.Id.coffeeCupsInput);
        _alcoholServingsInput = FindViewById<EditText>(Resource.Id.alcoholServingsInput);
        _sexSpinner = FindViewById<Spinner>(Resource.Id.sexSpinner);
        _activitySpinner = FindViewById<Spinner>(Resource.Id.activitySpinner);
        _climateSpinner = FindViewById<Spinner>(Resource.Id.climateSpinner);
        _sweatSpinner = FindViewById<Spinner>(Resource.Id.sweatSpinner);
        _bodySignalSpinner = FindViewById<Spinner>(Resource.Id.bodySignalSpinner);
        _doshaSpinner = FindViewById<Spinner>(Resource.Id.doshaSpinner);
        _pregnancyCheckbox = FindViewById<CheckBox>(Resource.Id.pregnancyCheckbox);
        _kidneyCheckbox = FindViewById<CheckBox>(Resource.Id.kidneyCheckbox);
        _heartCheckbox = FindViewById<CheckBox>(Resource.Id.heartCheckbox);
        _fluidRestrictionCheckbox = FindViewById<CheckBox>(Resource.Id.fluidRestrictionCheckbox);

        SetSpinnerItems(_sexSpinner, "Zena", "Muz", "Inak");
        SetSpinnerItems(_activitySpinner, "Nizka", "Stredna", "Vysoka");
        SetSpinnerItems(_climateSpinner, "Chladne", "Mierne", "Teple");
        SetSpinnerItems(_sweatSpinner, "Nizke", "Stredne", "Vysoke");
        SetSpinnerItems(_bodySignalSpinner, "Skor suchy a rychly", "Vyrovnany", "Skor horuci", "Skor tazsi a pokojny");
        SetSpinnerItems(_doshaSpinner, "Zmiesany profil", "Vata", "Pitta", "Kapha");
    }

    private void AdaptSummaryLayout()
    {
        var configuration = Resources!.Configuration!;
        if (configuration.FontScale <= 1.15f && configuration.ScreenWidthDp >= 360) return;
        var summary = FindViewById<LinearLayout>(Resource.Id.heroStats)!;
        summary.Orientation = Orientation.Vertical;
        for (var i = 0; i < summary.ChildCount; i++)
            summary.GetChildAt(i)!.LayoutParameters = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent)
                { TopMargin = (int)(8 * Resources.DisplayMetrics!.Density) };
    }

    private void AdaptNavigationLayout()
    {
        var configuration = Resources!.Configuration!;
        if (configuration.FontScale <= 1.3f || configuration.ScreenWidthDp >= 480) return;
        var navigation = FindViewById<LinearLayout>(Resource.Id.mainNavigation)!;
        var buttons = new[] { Resource.Id.navToday, Resource.Id.navHistory, Resource.Id.navProfile, Resource.Id.navSettings }
            .Select(id => FindViewById<RadioButton>(id)!).ToArray();
        navigation.RemoveAllViews();
        navigation.Orientation = Orientation.Vertical;
        for (var index = 0; index < buttons.Length; index += 2)
        {
            var row = new LinearLayout(this) { Orientation = Orientation.Horizontal };
            row.AddView(buttons[index], new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1));
            row.AddView(buttons[index + 1], new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1));
            navigation.AddView(row, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent));
        }
    }

    private void HydrateInputs()
    {
        if (_manualGoalInput is null || _manualRemindersInput is null || _manualStartInput is null || _manualEndInput is null)
        {
            return;
        }

        _manualGoalInput.Text = _state.GoalMl.ToString();
        _manualRemindersInput.Text = _state.RemindersPerDay.ToString();
        _manualStartInput.Text = _state.StartTime;
        _manualEndInput.Text = _state.EndTime;
        SetSpinnerSelection(_reminderModeSpinner, !_state.RemindersEnabled ? 2 : _state.EveningReminder ? 1 : 0);
        if (_eveningTimeInput is not null) _eveningTimeInput.Text = _state.EveningReminderTime;
        UpdateReminderInputs();

        if (_weightInput is not null) _weightInput.Text = _state.WeightKg.ToString("0.#");
        if (_heightInput is not null) _heightInput.Text = _state.HeightCm.ToString("0.#");
        if (_workoutMinutesInput is not null) _workoutMinutesInput.Text = _state.WorkoutMinutes.ToString();
        if (_coffeeCupsInput is not null) _coffeeCupsInput.Text = _state.CoffeeCups.ToString();
        if (_alcoholServingsInput is not null) _alcoholServingsInput.Text = _state.AlcoholServings.ToString();
        if (_birthDateInput is not null) _birthDateInput.Text = _state.BirthDate;
        if (_nameInput is not null) _nameInput.Text = _state.Name;
        if (_pregnancyCheckbox is not null) _pregnancyCheckbox.Checked = _state.IsPregnantOrBreastfeeding;
        if (_kidneyCheckbox is not null) _kidneyCheckbox.Checked = _state.HasKidneyCondition;
        if (_heartCheckbox is not null) _heartCheckbox.Checked = _state.HasHeartCondition;
        if (_fluidRestrictionCheckbox is not null) _fluidRestrictionCheckbox.Checked = _state.HasFluidRestriction;

        SetSpinnerSelection(_sexSpinner, _state.Sex switch
        {
            "male" => 1,
            "other" => 2,
            _ => 0
        });
        SetSpinnerSelection(_activitySpinner, _state.Activity switch
        {
            "high" => 2,
            "medium" => 1,
            _ => 0
        });
        SetSpinnerSelection(_climateSpinner, _state.Climate switch
        {
            "hot" => 2,
            "temperate" => 1,
            _ => 0
        });
        SetSpinnerSelection(_bodySignalSpinner, _state.BodySignal switch
        {
            "balanced" => 1,
            "heated" => 2,
            "heavy" => 3,
            _ => 0
        });
        SetSpinnerSelection(_sweatSpinner, _state.SweatLevel switch
        {
            "high" => 2,
            "medium" => 1,
            _ => 0
        });
        SetSpinnerSelection(_doshaSpinner, _state.Dosha switch
        {
            "vata" => 1,
            "pitta" => 2,
            "kapha" => 3,
            _ => 0
        });
    }

    private void WireEvents()
    {
        FindViewById<Button>(Resource.Id.add150Button)!.Click += (_, _) => AddWater(150);
        FindViewById<Button>(Resource.Id.add250Button)!.Click += (_, _) => AddWater(250);
        FindViewById<Button>(Resource.Id.add330Button)!.Click += (_, _) => AddWater(330);
        FindViewById<Button>(Resource.Id.add500Button)!.Click += (_, _) => AddWater(500);
        FindViewById<Button>(Resource.Id.resetTodayButton)!.Click += (_, _) => ResetToday();
        FindViewById<Button>(Resource.Id.saveManualButton)!.Click += (_, _) => SaveManualPlan();
        FindViewById<Button>(Resource.Id.calculateButton)!.Click += (_, _) => CalculateRecommendation();
        FindViewById<Button>(Resource.Id.enableNotificationsButton)!.Click += (_, _) => RequestNotificationPermissionIfNeeded();
        FindViewById<Button>(Resource.Id.scheduleRemindersButton)!.Click += (_, _) => ScheduleReminders();
        if (_reminderModeSpinner is not null)
            _reminderModeSpinner.ItemSelected += (_, _) => UpdateReminderInputs();
        if (_openInsightsButton is not null)
        {
            _openInsightsButton.Click += (_, _) => StartActivity(typeof(InsightsActivity));
        }
    }

    private void AddWater(int amountMl)
    {
        PersistAndRender(state => state.AddConsumed(amountMl), preservePending: false);
    }

    private void ResetToday()
    {
        var dialog = new AlertDialog.Builder(this);
        dialog.SetTitle("Vymazat dnesne pitie?");
        dialog.SetMessage("Odstrania sa dnesne davky aj ich casy. Historia starsich dni zostane zachovana.");
        dialog.SetNegativeButton("Ponechat", (_, _) => { });
        dialog.SetPositiveButton("Vymazat dnesok", (_, _) =>
            {
                PersistAndRender(state => state.ResetForToday(forceReset: true), preservePending: false);
            });
        dialog.Show();
    }

    private void SaveManualPlan()
    {
        foreach (var field in new[] { _manualGoalInput, _manualRemindersInput, _manualStartInput, _manualEndInput })
            if (field is not null) field.Error = null;
        if (!int.TryParse(_manualGoalInput?.Text, out var goal) ||
            !int.TryParse(_manualRemindersInput?.Text, out var count))
        {
            ShowInputError(!int.TryParse(_manualGoalInput?.Text, out _) ? _manualGoalInput : _manualRemindersInput,
                "Zadaj ciel 500 az 5000 ml a 1 az 16 pripomienok.");
            return;
        }
        var plan = new ManualPlan(goal, count,
            _manualStartInput?.Text?.Trim() ?? "", _manualEndInput?.Text?.Trim() ?? "");
        try
        {
            plan.Validate();
        }
        catch (InvalidDataException ex)
        {
            ShowInputError(goal is < 500 or > 5000 ? _manualGoalInput :
                count is < 1 or > 16 ? _manualRemindersInput : _manualEndInput, ex.Message);
            return;
        }
        if (!PersistAndRender(state => state.ApplyManualPlan(plan))) return;
        Toast.MakeText(this, "Manualny rezim ulozeny.", ToastLength.Short)?.Show();
    }

    private static void ShowInputError(EditText? field, string message)
    {
        if (field is null) return;
        field.Error = message;
        field.RequestFocus();
    }

    private void CalculateRecommendation()
    {
        var planCalculated = false;
        if (!PersistAndRender(state =>
        {
            state.Name = _nameInput?.Text?.Trim() ?? string.Empty;
            state.BirthDate = _birthDateInput?.Text?.Trim() ?? string.Empty;
            state.WeightKg = ParseDouble(_weightInput?.Text, 70, 30, 250);
            state.HeightCm = ParseDouble(_heightInput?.Text, 170, 120, 230);
            state.WorkoutMinutes = ParseInt(_workoutMinutesInput?.Text, 30, 0, 300);
            state.CoffeeCups = ParseInt(_coffeeCupsInput?.Text, 0, 0, 12);
            state.AlcoholServings = ParseInt(_alcoholServingsInput?.Text, 0, 0, 12);
            state.Sex = GetSexKey(_sexSpinner?.SelectedItemPosition ?? 0);
            state.Activity = GetActivityKey(_activitySpinner?.SelectedItemPosition ?? 1);
            state.Climate = GetClimateKey(_climateSpinner?.SelectedItemPosition ?? 1);
            state.SweatLevel = GetSweatKey(_sweatSpinner?.SelectedItemPosition ?? 1);
            state.BodySignal = GetBodySignalKey(_bodySignalSpinner?.SelectedItemPosition ?? 1);
            state.Dosha = GetDoshaKey(_doshaSpinner?.SelectedItemPosition ?? 0);
            state.IsPregnantOrBreastfeeding = _pregnancyCheckbox?.Checked ?? false;
            state.HasKidneyCondition = _kidneyCheckbox?.Checked ?? false;
            state.HasHeartCondition = _heartCheckbox?.Checked ?? false;
            state.HasFluidRestriction = _fluidRestrictionCheckbox?.Checked ?? false;
            planCalculated = state.UpdateRecommendation().PlanCalculated;
        })) return;
        HydrateInputs();
        Toast.MakeText(this, planCalculated
            ? "Orientacny odhad pouzity."
            : "Odhad sa nepouzil. Ulozeny ciel a plan zostali zachovane.", ToastLength.Long)?.Show();
    }

    private void ScheduleReminders()
    {
        var mode = _reminderModeSpinner?.SelectedItemPosition ?? 2;
        var start = TimeSpan.Zero;
        var end = TimeSpan.Zero;
        var count = 0;
        if (mode == 1 && !TimeSpan.TryParseExact(_eveningTimeInput?.Text, @"hh\:mm",
            System.Globalization.CultureInfo.InvariantCulture, out _))
        {
            Toast.MakeText(this, "Zadaj vecerny cas vo formate HH:mm (00:00 az 23:59).", ToastLength.Long)?.Show();
            return;
        }
        if (mode == 0)
        {
            if (!TimeSpan.TryParseExact(_manualStartInput?.Text, @"hh\:mm", System.Globalization.CultureInfo.InvariantCulture, out start) ||
                !TimeSpan.TryParseExact(_manualEndInput?.Text, @"hh\:mm", System.Globalization.CultureInfo.InvariantCulture, out end) || end <= start ||
                !int.TryParse(_manualRemindersInput?.Text, out count) || count < 1 || count > 16)
            {
                Toast.MakeText(this, "Zadaj casy HH:mm, koniec neskor ako zaciatok a 1 az 16 pripomienok.", ToastLength.Long)?.Show();
                return;
            }
        }
        if (!PersistAndRender(state =>
        {
            if (mode == 0)
            {
                state.StartTime = start.ToString(@"hh\:mm");
                state.EndTime = end.ToString(@"hh\:mm");
                state.RemindersPerDay = count;
                state.Schedule = HydrationCalculator.BuildSchedule(state.StartTime, state.EndTime, count);
            }
            state.RemindersEnabled = mode != 2;
            state.EveningReminder = mode == 1;
            state.NextReminderUtc = 0;
            if (mode == 1) state.EveningReminderTime = _eveningTimeInput!.Text!;
        })) return;
        if (_state.RemindersEnabled) RequestNotificationPermissionIfNeeded();
        Toast.MakeText(this, "Nastavenie upozorneni ulozene.", ToastLength.Short)?.Show();
    }

    private void UpdateReminderInputs()
    {
        var mode = _reminderModeSpinner?.SelectedItemPosition ?? 2;
        foreach (var input in new[] { _manualRemindersInput, _manualStartInput, _manualEndInput })
            if (input is not null) input.Visibility = mode == 0 ? ViewStates.Visible : ViewStates.Gone;
        if (_eveningTimeInput is not null) _eveningTimeInput.Visibility = mode == 1 ? ViewStates.Visible : ViewStates.Gone;
        foreach (var id in new[] { Resource.Id.manualRemindersInputLabel, Resource.Id.manualStartInputLabel, Resource.Id.manualEndInputLabel })
            FindViewById<TextView>(id)!.Visibility = mode == 0 ? ViewStates.Visible : ViewStates.Gone;
        FindViewById<TextView>(Resource.Id.eveningTimeInputLabel)!.Visibility = mode == 1 ? ViewStates.Visible : ViewStates.Gone;
        FindViewById<Button>(Resource.Id.enableNotificationsButton)!.Visibility = mode == 2 ? ViewStates.Gone : ViewStates.Visible;
    }

    private void CancelReminders(bool showToast = true)
    {
        if (!PersistAndRender(state => state.RemindersEnabled = false)) return;
        if (showToast) Toast.MakeText(this, "Pripomienky vypnute.", ToastLength.Short)?.Show();
    }

    private void Render()
    {
        if (_consumedText is null || _goalText is null || _progressBar is null || _progressText is null ||
            _recommendedGoalText is null || _recommendedScheduleText is null || _elementProfileText is null ||
            _notesText is null || _breakdownText is null || _safetyText is null || _scheduleText is null ||
            _stats7DayText is null || _stats30DayText is null || _historyPreviewText is null ||
            _chart7DayText is null || _chart30DayText is null || _streakTrendText is null || _dayPartText is null ||
            _reminderStrategyText is null ||
            _nextReminderText is null)
        {
            return;
        }

        _consumedText.Text = $"{_state.ConsumedMl} ml";
        _goalText.Text = $"{_state.GoalMl} ml";

        var progress = _state.GoalMl > 0 ? (int)Math.Min(100, Math.Round(_state.ConsumedMl * 100d / _state.GoalMl)) : 0;
        _progressBar.Progress = progress;
        _progressBar.ContentDescription = $"Dnes zaznamenane {_state.ConsumedMl} ml z ciela {_state.GoalMl} ml, {progress} percent.";
        _progressText.Text = $"{progress} % denneho ciela";
        _nextReminderText.Text = GetNextReminderLabel();
        FindViewById<TextView>(Resource.Id.todayDateText)!.Text =
            DateTime.Now.ToString("dddd d. MMMM", System.Globalization.CultureInfo.GetCultureInfo("sk-SK"));

        _recommendedGoalText.Text = _state.RecommendedGoalMl > 0 ? $"{_state.RecommendedGoalMl} ml" : "Bez odhadu";
        _recommendedScheduleText.Text = _state.RecommendedRemindersPerDay > 0 ? $"{_state.RecommendedRemindersPerDay}x denne" : "Bez odhadu";
        _elementProfileText.Text = string.IsNullOrWhiteSpace(_state.ElementProfile)
            ? "Ilustracny profil nie je vytvoreny."
            : _state.ElementProfile;
        _notesText.Text = string.IsNullOrWhiteSpace(_state.RecommendationNotes)
            ? "Vypln dotaznik a appka pripravi orientacny wellness plan hydratacie."
            : _state.RecommendationNotes;
        _breakdownText.Text = string.IsNullOrWhiteSpace(_state.RecommendationBreakdown)
            ? "Tu sa po vypocte objavi rozpis, z coho sa vysledok sklada."
            : _state.RecommendationBreakdown;
        _safetyText.Text = string.IsNullOrWhiteSpace(_state.SafetyMessage)
            ? "Appka nepotvrdzuje vhodnost denneho ciela. Pri oznacenom zdravotnom obmedzeni automaticky odhad ciel neprepise."
            : _state.SafetyMessage;

        var doseMl = _state.Schedule.Count > 0 ? (int)Math.Round((double)_state.GoalMl / _state.Schedule.Count) : 0;
        var displayedSchedule = _state.ActiveReminderSchedule;
        _scheduleText.Text = displayedSchedule.Count == 0
            ? "Zatial nie je vytvoreny harmonogram."
            : string.Join(System.Environment.NewLine, displayedSchedule.Select((time, index) =>
                $"Kontrola pitia okolo {time}"));
        _reminderStrategyText.Text = string.IsNullOrWhiteSpace(_state.ActiveReminderSummary)
            ? "Vyber rezim v casti Upozornenia a uloz nastavenie. Plan respektuje denny rozsah a zaznamenany objem."
            : _state.ActiveReminderSummary;

        var stats7 = _state.CalculateStats(7);
        var stats30 = _state.CalculateStats(30);
        _stats7DayText.Text = FormatStats("Poslednych 7 dni", stats7);
        _stats30DayText.Text = FormatStats("Poslednych 30 dni", stats30);
        _historyPreviewText.Text = FormatHistoryPreview(_state.History);
        _chart7DayText.Text = BuildMiniChart("Mini graf 7 dni", stats7.Records);
        _chart30DayText.Text = BuildMiniChart("Mini graf 30 dni", stats30.Records, maxItems: 10);
        _streakTrendText.Text = BuildStreakTrendText(stats7, stats30);
        _dayPartText.Text = BuildDayPartText(stats30.DayParts);
    }

    private bool PersistAndRender(Action<AppState>? change = null, bool preservePending = true)
    {
        if (_preferences is null || _storageUnavailable) return false;
        try
        {
            _state = AppStateStorage.Update(_preferences, state =>
            {
                state.ResetForToday();
                change?.Invoke(state);
                state.Schedule = HydrationCalculator.BuildSchedule(state.StartTime, state.EndTime, state.RemindersPerDay);
                ReminderScheduler.Refresh(this, state, preservePending);
            });
            Render();
            return true;
        }
        catch (Exception ex) when (StorageRecovery.IsStorageError(ex))
        {
            _storageUnavailable = true;
            StorageRecovery.Show(this);
            return false;
        }
    }

    private string GetNextReminderLabel()
    {
        if (!_state.RemindersEnabled) return "Vypnuté";
        if (_state.NextReminderUtc <= 0) return "Neplánovaná";
        var next = DateTimeOffset.FromUnixTimeMilliseconds(_state.NextReminderUtc).LocalDateTime;
        var day = next.Date == DateTime.Today ? "Dnes" : next.Date == DateTime.Today.AddDays(1) ? "Zajtra" : next.ToString("dd.MM.");
        return $"{day} o {next:HH:mm}";
    }

    private string GetLegacyReminderLabel()
    {
        var source = _state.ActiveReminderSchedule.Count > 0 ? _state.ActiveReminderSchedule : _state.Schedule;
        var next = source
            .Select(time => new { Time = time, DateTime = DateTime.Today.Add(TimeSpan.Parse(time)) })
            .FirstOrDefault(entry => entry.DateTime > DateTime.Now);

        return next?.Time ?? "Dnes uz ziadna";
    }

    private PendingIntent? CreateReminderPendingIntent(int requestCode, string time, int doseMl, string message = "", PendingIntentFlags extraFlags = PendingIntentFlags.UpdateCurrent)
    {
        var intent = new Intent(this, typeof(ReminderReceiver));
        intent.SetAction(ReminderReceiver.ActionReminder);
        intent.PutExtra(ReminderReceiver.ExtraTime, time);
        intent.PutExtra(ReminderReceiver.ExtraDoseMl, doseMl);
        intent.PutExtra(ReminderReceiver.ExtraMessage, message);
        var flags = extraFlags | PendingIntentFlags.Immutable;
        return PendingIntent.GetBroadcast(this, requestCode, intent, flags);
    }

    private void RequestNotificationPermissionIfNeeded()
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(33))
        {
            return;
        }

        if (CheckSelfPermission(Manifest.Permission.PostNotifications) != Permission.Granted)
        {
            RequestPermissions([Manifest.Permission.PostNotifications], NotificationPermissionRequestCode);
        }
    }

    private void CreateNotificationChannel()
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(26))
        {
            return;
        }

        var manager = (NotificationManager?)GetSystemService(NotificationService);
        if (manager is null)
        {
            return;
        }

        var channel = new NotificationChannel(ReminderReceiver.ChannelId, "DrinkWater pripomienky", NotificationImportance.High)
        {
            Description = "Upozornenia na pitie vody"
        };

        manager.CreateNotificationChannel(channel);
    }

    private static void SetSpinnerItems(Spinner? spinner, params string[] items)
    {
        if (spinner is null)
        {
            return;
        }

        var adapter = new ArrayAdapter<string>(spinner.Context!, 17367048, items);
        adapter.SetDropDownViewResource(17367049);
        spinner.Adapter = adapter;
    }

    private static void SetSpinnerSelection(Spinner? spinner, int position)
    {
        if (spinner is null || spinner.Adapter is null || spinner.Adapter.Count <= position)
        {
            return;
        }

        spinner.SetSelection(position);
    }

    private static int ParseInt(string? value, int fallback, int min, int max)
    {
        return int.TryParse(value, out var parsed) ? Math.Clamp(parsed, min, max) : fallback;
    }

    private static double ParseDouble(string? value, double fallback, double min, double max)
    {
        return double.TryParse(value?.Replace(',', '.'), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var parsed)
            ? Math.Clamp(parsed, min, max)
            : fallback;
    }

    private static string GetSexKey(int selectedIndex) => selectedIndex switch
    {
        1 => "male",
        2 => "other",
        _ => "female"
    };

    private static string GetActivityKey(int selectedIndex) => selectedIndex switch
    {
        2 => "high",
        1 => "medium",
        _ => "low"
    };

    private static string GetClimateKey(int selectedIndex) => selectedIndex switch
    {
        2 => "hot",
        1 => "temperate",
        _ => "cool"
    };

    private static string GetBodySignalKey(int selectedIndex) => selectedIndex switch
    {
        3 => "heavy",
        2 => "heated",
        1 => "balanced",
        _ => "dry"
    };

    private static string GetSweatKey(int selectedIndex) => selectedIndex switch
    {
        2 => "high",
        1 => "medium",
        _ => "low"
    };

    private static string GetDoshaKey(int selectedIndex) => selectedIndex switch
    {
        3 => "kapha",
        2 => "pitta",
        1 => "vata",
        _ => "mixed"
    };

    private static string FormatStats(string title, HydrationStats stats)
    {
        return string.Join(
            System.Environment.NewLine,
            [
                title,
                $"Spolu: {stats.TotalConsumedMl} ml",
                $"Priemer na den: {stats.AveragePerDayMl} ml",
                $"Aktivne dni: {stats.ActiveDays}/{stats.WindowDays}",
                $"Splneny ciel: {stats.GoalHitDays}/{stats.WindowDays}",
                $"Konzistentnost: {stats.ConsistencyPercent} %"
            ]);
    }

    private static string FormatHistoryPreview(List<DailyHydrationRecord> history)
    {
        var latest = history
            .OrderByDescending(item => item.Date)
            .Take(7)
            .Select(item => $"{item.Date}: {item.ConsumedMl}/{item.GoalMl} ml")
            .ToList();

        if (latest.Count == 0)
        {
            return "Zatial este nie je zaznamenana ziadna historia pitia.";
        }

        return string.Join(System.Environment.NewLine, latest);
    }

    private static string BuildMiniChart(string title, List<DailyHydrationRecord> records, int maxItems = 7)
    {
        var relevant = records
            .OrderByDescending(item => item.Date)
            .Take(maxItems)
            .OrderBy(item => item.Date)
            .ToList();

        if (relevant.Count == 0)
        {
            return $"{title}{System.Environment.NewLine}Zatial bez dat.";
        }

        var maxValue = Math.Max(1, relevant.Max(item => Math.Max(item.ConsumedMl, item.GoalMl)));
        var lines = new List<string> { title };

        foreach (var item in relevant)
        {
            var label = item.Date.Length >= 5 ? item.Date[^5..] : item.Date;
            var barLength = (int)Math.Round(item.ConsumedMl * 10d / maxValue);
            var bar = new string('█', Math.Max(0, barLength));
            if (string.IsNullOrEmpty(bar))
            {
                bar = "·";
            }

            lines.Add($"{label} {bar} {item.ConsumedMl} ml");
        }

        return string.Join(System.Environment.NewLine, lines);
    }

    private static string BuildStreakTrendText(HydrationStats stats7, HydrationStats stats30)
    {
        var shortTrend = DescribeTrend(stats7.TrendMl);
        var longTrend = DescribeTrend(stats30.TrendMl);

        return string.Join(
            System.Environment.NewLine,
            [
                "Streak a trend",
                $"Aktualny streak splneneho ciela: {stats30.CurrentStreak} dni",
                $"Trend 7 dni: {shortTrend}",
                $"Trend 30 dni: {longTrend}"
            ]);
    }

    private static string BuildDayPartText(DayPartStats stats)
    {
        var weakest = "rano";
        var weakestValue = stats.MorningMl;

        if (stats.NoonMl < weakestValue)
        {
            weakest = "obed";
            weakestValue = stats.NoonMl;
        }

        if (stats.EveningMl < weakestValue)
        {
            weakest = "vecer";
        }

        return string.Join(
            System.Environment.NewLine,
            [
                "Rozdelenie pitia",
                $"Rano: {stats.MorningMl} ml",
                $"Obed: {stats.NoonMl} ml",
                $"Vecer: {stats.EveningMl} ml",
                $"Najslabsia cast dna: {weakest}"
            ]);
    }

    private static string DescribeTrend(int trendMl)
    {
        if (trendMl > 120)
        {
            return $"rastie o cca {trendMl} ml";
        }

        if (trendMl < -120)
        {
            return $"klesa o cca {Math.Abs(trendMl)} ml";
        }

        return "stabilny";
    }
}
