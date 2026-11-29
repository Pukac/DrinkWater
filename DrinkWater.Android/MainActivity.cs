using Android;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Views;
using Android.Widget;

namespace DrinkWater.Android;

[Activity(Label = "@string/app_name", MainLauncher = true, Exported = true, Theme = "@style/MainTheme")]
public class MainActivity : LocalizedActivity
{
    private const int NotificationPermissionRequestCode = 1107;

    private AppState _state = AppState.CreateDefault();
    private Bundle _inputDefaults = null!;
    private AppState? _historyRenderedFor;
    private AppState? _historyRenderingFor;
    private bool _storageUnavailable;
    private bool _observingReminders;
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

        _inputDefaults = savedInstanceState?.GetBundle("input_defaults") ?? new Bundle();
        BindViews();
        AppLanguage.BindSelector(FindViewById<RadioGroup>(Resource.Id.languageSelector)!, OnLanguageChanged);
        ReminderReceiver.EnsureChannel(this);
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
            catch (ActivityNotFoundException) { Toast.MakeText(this, GetString(Resource.String.screen_phone_settings_hint), ToastLength.Long)?.Show(); }
        };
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

    protected override void OnSaveInstanceState(Bundle outState)
    {
        outState.PutInt("selected_page", (int)_selectedPage);
        outState.PutBundle("input_defaults", _inputDefaults);
        base.OnSaveInstanceState(outState);
    }

    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        if (!_storageUnavailable) SelectPage(Resource.Id.navToday);
    }

    private async void SelectPage(int checkedId)
    {
        if (_storageUnavailable) return;
        var pages = new[] {
            (Button: Resource.Id.navToday, Content: Resource.Id.todayPage, Page: MainPage.Today, Title: GetString(Resource.String.screen_today)),
            (Button: Resource.Id.navHistory, Content: Resource.Id.historyPage, Page: MainPage.History, Title: GetString(Resource.String.screen_history)),
            (Button: Resource.Id.navProfile, Content: Resource.Id.profilePage, Page: MainPage.Profile, Title: GetString(Resource.String.screen_profile)),
            (Button: Resource.Id.navSettings, Content: Resource.Id.settingsPage, Page: MainPage.Settings, Title: GetString(Resource.String.screen_settings))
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
        var today = DateTime.Today.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        if (_state.LastTrackedDate != today)
            await UpdateScreenAsync(readOnly: true);
        else
            RenderHistory();
    }

    public override async void OnRequestPermissionsResult(int requestCode, string[] permissions, Permission[] grantResults)
    {
        base.OnRequestPermissionsResult(requestCode, permissions, grantResults);

        if (requestCode == NotificationPermissionRequestCode)
        {
            var granted = grantResults.Length > 0 && grantResults[0] == Permission.Granted;
            if (await UpdateScreenAsync(refreshCustom: true))
                Toast.MakeText(this, granted ? GetString(Resource.String.screen_notifications_allowed) : GetString(Resource.String.screen_notifications_denied), ToastLength.Short)?.Show();
        }
    }

    protected override async void OnResume()
    {
        base.OnResume();
        // Recovery is retried explicitly, including after returning from BackupActivity.
        // Automatic recreation here would loop when reads work but every commit fails.
        if (_storageUnavailable) return;
        ReminderReceiver.StateChanged += OnReminderStateChanged;
        _observingReminders = true;
        await UpdateScreenAsync(refreshCustom: true);
    }

    protected override void OnPause()
    {
        _observingReminders = false;
        ReminderReceiver.StateChanged -= OnReminderStateChanged;
        base.OnPause();
    }

    private void OnReminderStateChanged(AppState state) => RunOnUiThread(() =>
    {
        if (!_observingReminders || _storageUnavailable || IsFinishing || IsDestroyed) return;
        _state = state;
        Render();
    });

    private void OnLanguageChanged()
    {
        // Android restores EditText errors with the draft when the activity is recreated.
        foreach (var field in new[] { _manualGoalInput, _manualRemindersInput, _manualStartInput, _manualEndInput })
        {
            if (field?.Error is null) continue;
            field.Error = DomainText.Get(field == _manualGoalInput || field == _manualRemindersInput ? "ManualRange" : "ManualTime");
        }
        Recreate();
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
        SetSpinnerItems(_reminderModeSpinner, Resource.Array.screen_reminder_mode_options);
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

        SetSpinnerItems(_sexSpinner, Resource.Array.screen_sex_options);
        SetSpinnerItems(_activitySpinner, Resource.Array.screen_activity_options);
        SetSpinnerItems(_climateSpinner, Resource.Array.screen_climate_options);
        SetSpinnerItems(_sweatSpinner, Resource.Array.screen_sweat_options);
        SetSpinnerItems(_bodySignalSpinner, Resource.Array.screen_body_signal_options);
        SetSpinnerItems(_doshaSpinner, Resource.Array.screen_dosha_options);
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

        Text(_manualGoalInput, _state.GoalMl.ToString());
        Text(_manualRemindersInput, _state.RemindersPerDay.ToString());
        Text(_manualStartInput, _state.StartTime);
        Text(_manualEndInput, _state.EndTime);
        Selection(_reminderModeSpinner, !_state.RemindersEnabled ? 2 : _state.EveningReminder ? 1 : 0);
        Text(_eveningTimeInput, _state.EveningReminderTime);
        UpdateReminderInputs();

        Text(_weightInput, _state.WeightKg.ToString("0.#", AppLanguage.SelectedCulture));
        Text(_heightInput, _state.HeightCm.ToString("0.#", AppLanguage.SelectedCulture));
        Text(_workoutMinutesInput, _state.WorkoutMinutes.ToString());
        Text(_coffeeCupsInput, _state.CoffeeCups.ToString());
        Text(_alcoholServingsInput, _state.AlcoholServings.ToString());
        Text(_birthDateInput, _state.BirthDate);
        Text(_nameInput, _state.Name);
        Check(_pregnancyCheckbox, _state.IsPregnantOrBreastfeeding);
        Check(_kidneyCheckbox, _state.HasKidneyCondition);
        Check(_heartCheckbox, _state.HasHeartCondition);
        Check(_fluidRestrictionCheckbox, _state.HasFluidRestriction);

        Selection(_sexSpinner, _state.Sex switch
        {
            "male" => 1,
            "other" => 2,
            _ => 0
        });
        Selection(_activitySpinner, _state.Activity switch
        {
            "high" => 2,
            "medium" => 1,
            _ => 0
        });
        Selection(_climateSpinner, _state.Climate switch
        {
            "hot" => 2,
            "temperate" => 1,
            _ => 0
        });
        Selection(_bodySignalSpinner, _state.BodySignal switch
        {
            "balanced" => 1,
            "heated" => 2,
            "heavy" => 3,
            _ => 0
        });
        Selection(_sweatSpinner, _state.SweatLevel switch
        {
            "high" => 2,
            "medium" => 1,
            _ => 0
        });
        Selection(_doshaSpinner, _state.Dosha switch
        {
            "vata" => 1,
            "pitta" => 2,
            "kapha" => 3,
            _ => 0
        });

        void Text(EditText? view, string value)
        {
            if (view is not null) ApplyInput(view, value, () => view.Text = value);
        }

        void Check(CheckBox? view, bool value)
        {
            if (view is not null) ApplyInput(view, value.ToString(), () => view.Checked = value);
        }

        void Selection(Spinner? view, int value)
        {
            if (view is not null) ApplyInput(view, value.ToString(), () => SetSpinnerSelection(view, value));
        }
    }

    private void ApplyInput(View view, string value, Action apply)
    {
        var key = InputKey(view);
        var current = InputValue(view);
        var previous = _inputDefaults.GetString(key);
        if (previous is not null && previous != current) return;
        if (current != value) apply();
        _inputDefaults.PutString(key, value);
    }

    private Action CaptureSubmittedInputs(params View?[] views)
    {
        var submitted = views.OfType<View>().Select(view => (Key: InputKey(view), Value: InputValue(view))).ToArray();
        return () =>
        {
            foreach (var (key, value) in submitted) _inputDefaults.PutString(key, value);
        };
    }

    private static string InputKey(View view) => view.Id.ToString(System.Globalization.CultureInfo.InvariantCulture);

    private static string InputValue(View view) => view switch
    {
        EditText text => text.Text ?? "",
        Spinner spinner => spinner.SelectedItemPosition.ToString(),
        CheckBox check => check.Checked.ToString(),
        _ => throw new ArgumentException("Unsupported form control.", nameof(view))
    };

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

    private async void AddWater(int amountMl)
    {
        await UpdateScreenAsync((state, now) => state.AddConsumed(amountMl, now), preservePending: false);
    }

    private void ResetToday()
    {
        var dialog = new AlertDialog.Builder(this);
        dialog.SetTitle(GetString(Resource.String.screen_confirm_clear));
        dialog.SetMessage(GetString(Resource.String.screen_clear_message));
        dialog.SetNegativeButton(GetString(Resource.String.screen_keep), (_, _) => { });
        dialog.SetPositiveButton(GetString(Resource.String.screen_clear_today_action), async (_, _) =>
            {
                await UpdateScreenAsync((state, now) => state.ResetForToday(forceReset: true, localNow: now), preservePending: false);
            });
        dialog.Show();
    }

    private async void SaveManualPlan()
    {
        foreach (var field in new[] { _manualGoalInput, _manualRemindersInput, _manualStartInput, _manualEndInput })
            if (field is not null) field.Error = null;
        if (!int.TryParse(_manualGoalInput?.Text, out var goal) ||
            !int.TryParse(_manualRemindersInput?.Text, out var count))
        {
            ShowInputError(!int.TryParse(_manualGoalInput?.Text, out _) ? _manualGoalInput : _manualRemindersInput,
                DomainText.Get("ManualRange"));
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
        var submitted = CaptureSubmittedInputs(_manualGoalInput, _manualRemindersInput, _manualStartInput, _manualEndInput);
        if (!await UpdateScreenAsync((state, now) => state.ApplyManualPlan(plan, now), acceptInputs: submitted)) return;
        Toast.MakeText(this, GetString(Resource.String.screen_manual_saved), ToastLength.Short)?.Show();
    }

    private static void ShowInputError(EditText? field, string message)
    {
        if (field is null) return;
        field.Error = message;
        field.RequestFocus();
    }

    private async void CalculateRecommendation()
    {
        var profile = new
        {
            Name = _nameInput?.Text?.Trim() ?? "",
            BirthDate = _birthDateInput?.Text?.Trim() ?? "",
            WeightKg = ParseDouble(_weightInput?.Text, 70, 30, 250),
            HeightCm = ParseDouble(_heightInput?.Text, 170, 120, 230),
            WorkoutMinutes = ParseInt(_workoutMinutesInput?.Text, 30, 0, 300),
            CoffeeCups = ParseInt(_coffeeCupsInput?.Text, 0, 0, 12),
            AlcoholServings = ParseInt(_alcoholServingsInput?.Text, 0, 0, 12),
            Sex = GetSexKey(_sexSpinner?.SelectedItemPosition ?? 0),
            Activity = GetActivityKey(_activitySpinner?.SelectedItemPosition ?? 1),
            Climate = GetClimateKey(_climateSpinner?.SelectedItemPosition ?? 1),
            SweatLevel = GetSweatKey(_sweatSpinner?.SelectedItemPosition ?? 1),
            BodySignal = GetBodySignalKey(_bodySignalSpinner?.SelectedItemPosition ?? 1),
            Dosha = GetDoshaKey(_doshaSpinner?.SelectedItemPosition ?? 0),
            IsPregnantOrBreastfeeding = _pregnancyCheckbox?.Checked ?? false,
            HasKidneyCondition = _kidneyCheckbox?.Checked ?? false,
            HasHeartCondition = _heartCheckbox?.Checked ?? false,
            HasFluidRestriction = _fluidRestrictionCheckbox?.Checked ?? false
        };
        var submitted = CaptureSubmittedInputs(_nameInput, _birthDateInput, _weightInput, _heightInput,
            _workoutMinutesInput, _coffeeCupsInput, _alcoholServingsInput, _sexSpinner, _activitySpinner,
            _climateSpinner, _sweatSpinner, _bodySignalSpinner, _doshaSpinner, _pregnancyCheckbox,
            _kidneyCheckbox, _heartCheckbox, _fluidRestrictionCheckbox);
        var planCalculated = false;
        if (!await UpdateScreenAsync((state, now) =>
        {
            state.Name = profile.Name;
            state.BirthDate = profile.BirthDate;
            state.WeightKg = profile.WeightKg;
            state.HeightCm = profile.HeightCm;
            state.WorkoutMinutes = profile.WorkoutMinutes;
            state.CoffeeCups = profile.CoffeeCups;
            state.AlcoholServings = profile.AlcoholServings;
            state.Sex = profile.Sex;
            state.Activity = profile.Activity;
            state.Climate = profile.Climate;
            state.SweatLevel = profile.SweatLevel;
            state.BodySignal = profile.BodySignal;
            state.Dosha = profile.Dosha;
            state.IsPregnantOrBreastfeeding = profile.IsPregnantOrBreastfeeding;
            state.HasKidneyCondition = profile.HasKidneyCondition;
            state.HasHeartCondition = profile.HasHeartCondition;
            state.HasFluidRestriction = profile.HasFluidRestriction;
            planCalculated = state.UpdateRecommendation(now).PlanCalculated;
        }, acceptInputs: submitted)) return;
        Toast.MakeText(this, planCalculated
            ? GetString(Resource.String.screen_estimate_applied)
            : GetString(Resource.String.screen_estimate_skipped), ToastLength.Long)?.Show();
    }

    private async void ScheduleReminders()
    {
        var mode = _reminderModeSpinner?.SelectedItemPosition ?? 2;
        var start = TimeSpan.Zero;
        var end = TimeSpan.Zero;
        var count = 0;
        var eveningTime = _eveningTimeInput?.Text;
        if (mode == 1 && !TimeSpan.TryParseExact(eveningTime, @"hh\:mm",
            System.Globalization.CultureInfo.InvariantCulture, out _))
        {
            Toast.MakeText(this, GetString(Resource.String.screen_invalid_evening), ToastLength.Long)?.Show();
            return;
        }
        if (mode == 0)
        {
            if (!TimeSpan.TryParseExact(_manualStartInput?.Text, @"hh\:mm", System.Globalization.CultureInfo.InvariantCulture, out start) ||
                !TimeSpan.TryParseExact(_manualEndInput?.Text, @"hh\:mm", System.Globalization.CultureInfo.InvariantCulture, out end) || end <= start ||
                !int.TryParse(_manualRemindersInput?.Text, out count) || count < 1 || count > 16)
            {
                Toast.MakeText(this, GetString(Resource.String.screen_invalid_times), ToastLength.Long)?.Show();
                return;
            }
        }
        var submitted = mode switch
        {
            0 => CaptureSubmittedInputs(_reminderModeSpinner, _manualStartInput, _manualEndInput, _manualRemindersInput),
            1 => CaptureSubmittedInputs(_reminderModeSpinner, _eveningTimeInput),
            _ => CaptureSubmittedInputs(_reminderModeSpinner)
        };
        if (!await UpdateScreenAsync((state, _) =>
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
            if (mode == 1) state.EveningReminderTime = eveningTime!;
        }, acceptInputs: submitted)) return;
        if (_state.RemindersEnabled) RequestNotificationPermissionIfNeeded();
        Toast.MakeText(this, GetString(Resource.String.screen_notifications_saved), ToastLength.Short)?.Show();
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

    private async void CancelReminders(bool showToast = true)
    {
        if (!await UpdateScreenAsync((state, _) => state.RemindersEnabled = false)) return;
        if (showToast) Toast.MakeText(this, GetString(Resource.String.screen_reminders_off), ToastLength.Short)?.Show();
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
        _progressBar.ContentDescription = FormatText(Resource.String.screen_progress_accessible, _state.ConsumedMl, _state.GoalMl, progress);
        _progressText.Text = FormatText(Resource.String.screen_progress, progress);
        _nextReminderText.Text = GetNextReminderLabel();
        FindViewById<TextView>(Resource.Id.todayDateText)!.Text =
            DateTime.Now.ToString("D", AppLanguage.SelectedCulture);

        _recommendedGoalText.Text = _state.RecommendedGoalMl > 0 ? $"{_state.RecommendedGoalMl} ml" : GetString(Resource.String.screen_no_estimate);
        _recommendedScheduleText.Text = _state.RecommendedRemindersPerDay > 0 ? FormatText(Resource.String.screen_times_daily, _state.RecommendedRemindersPerDay) : GetString(Resource.String.screen_no_estimate);
        var recommendation = _state.GetRecommendationText();
        _elementProfileText.Text = string.IsNullOrWhiteSpace(recommendation.ElementProfile)
            ? GetString(Resource.String.screen_element_empty) : recommendation.ElementProfile;
        _notesText.Text = string.IsNullOrWhiteSpace(recommendation.Notes)
            ? GetString(Resource.String.screen_notes_empty) : recommendation.Notes;
        _breakdownText.Text = string.IsNullOrWhiteSpace(recommendation.Breakdown)
            ? GetString(Resource.String.screen_breakdown_empty) : recommendation.Breakdown;
        _safetyText.Text = string.IsNullOrWhiteSpace(recommendation.SafetyMessage)
            ? GetString(Resource.String.screen_safety_empty) : recommendation.SafetyMessage;

        var displayedSchedule = _state.ActiveReminderSchedule;
        _scheduleText.Text = displayedSchedule.Count == 0
            ? GetString(Resource.String.screen_no_schedule)
            : string.Join(System.Environment.NewLine, displayedSchedule.Select(time =>
                FormatText(Resource.String.screen_scheduled_check, time)));
        _reminderStrategyText.Text = ReminderScheduler.GetSummary(this, _state);

        RenderHistory();
    }

    private async void RenderHistory()
    {
        var state = _state;
        if (_selectedPage != MainPage.History || _stats7DayText is null ||
            ReferenceEquals(state, _historyRenderedFor) || ReferenceEquals(state, _historyRenderingFor)) return;

        _historyRenderingFor = state;
        var (stats7, stats30) = await Task.Run(() => (state.CalculateStats(7), state.CalculateStats(30)));
        if (ReferenceEquals(_historyRenderingFor, state)) _historyRenderingFor = null;
        if (!ReferenceEquals(_state, state) || IsDestroyed || IsFinishing ||
            _storageUnavailable || _selectedPage != MainPage.History) return;

        _historyRenderedFor = state;
        _stats7DayText.Text = FormatStats(GetString(Resource.String.screen_last_7), stats7);
        _stats30DayText!.Text = FormatStats(GetString(Resource.String.screen_last_30), stats30);
        _historyPreviewText!.Text = FormatHistoryPreview(state.History);
        _chart7DayText!.Text = BuildMiniChart(GetString(Resource.String.screen_mini_7), stats7.Records);
        _chart30DayText!.Text = BuildMiniChart(GetString(Resource.String.screen_mini_30), stats30.Records, maxItems: 10);
        _streakTrendText!.Text = BuildStreakTrendText(stats7, stats30);
        _dayPartText!.Text = BuildDayPartText(stats30.DayParts);
    }

    private async Task<bool> UpdateScreenAsync(Action<AppState, DateTime>? change = null,
        bool preservePending = true, bool refreshCustom = false, Action? acceptInputs = null, bool readOnly = false)
    {
        if (_storageUnavailable || IsFinishing || IsDestroyed) return false;
        var context = ApplicationContext!;
        try
        {
            var (state, alarmSynced) = await AppWork.Run(() =>
            {
                if (readOnly)
                {
                    var prefs = context.GetSharedPreferences(ReminderScheduler.Preferences, FileCreationMode.Private)!;
                    var snapshot = AppStateStorage.Load(prefs);
                    snapshot.ResetForToday();
                    return (snapshot, true);
                }
                if (refreshCustom) CustomReminderScheduler.TryRefresh(context);
                return ReminderScheduler.Update(context, change, preservePending);
            });
            if (IsFinishing || IsDestroyed || _storageUnavailable) return false;
            _state = state;
            acceptInputs?.Invoke();
            HydrateInputs();
            Render();
            if (!alarmSynced)
                Toast.MakeText(this, GetString(Resource.String.screen_reminder_sync_failed), ToastLength.Long)?.Show();
            return true;
        }
        catch (Exception ex) when (StorageRecovery.IsStorageError(ex))
        {
            if (IsFinishing || IsDestroyed || _storageUnavailable) return false;
            _storageUnavailable = true;
            StorageRecovery.Show(this);
            return false;
        }
    }

    private string GetNextReminderLabel()
    {
        if (!_state.RemindersEnabled) return GetString(Resource.String.screen_off);
        if (_state.NextReminderUtc <= 0) return GetString(Resource.String.screen_not_scheduled);
        var next = DateTimeOffset.FromUnixTimeMilliseconds(_state.NextReminderUtc).LocalDateTime;
        var day = next.Date == DateTime.Today ? GetString(Resource.String.screen_today) : next.Date == DateTime.Today.AddDays(1) ? GetString(Resource.String.screen_tomorrow) : next.ToString("d", AppLanguage.SelectedCulture);
        return FormatText(Resource.String.screen_reminder_at, day, next);
    }

    private string GetLegacyReminderLabel()
    {
        var source = _state.ActiveReminderSchedule.Count > 0 ? _state.ActiveReminderSchedule : _state.Schedule;
        var next = source
            .Select(time => new { Time = time, DateTime = DateTime.Today.Add(TimeSpan.Parse(time)) })
            .FirstOrDefault(entry => entry.DateTime > DateTime.Now);

        return next?.Time ?? GetString(Resource.String.screen_none_today);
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

    private void SetSpinnerItems(Spinner? spinner, int options)
    {
        if (spinner is null)
        {
            return;
        }

        var adapter = new ArrayAdapter<string>(spinner.Context!, 17367048, Resources!.GetStringArray(options));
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

    private string FormatStats(string title, HydrationStats stats)
    {
        return string.Join(
            System.Environment.NewLine,
            [
                title,
                FormatText(Resource.String.screen_total, stats.TotalConsumedMl),
                FormatText(Resource.String.screen_average_day, stats.AveragePerDayMl),
                FormatText(Resource.String.screen_active_days, stats.ActiveDays, stats.WindowDays),
                FormatText(Resource.String.screen_goal_days, stats.GoalHitDays, stats.WindowDays),
                FormatText(Resource.String.screen_consistency, stats.ConsistencyPercent)
            ]);
    }

    private string FormatHistoryPreview(List<DailyHydrationRecord> history)
    {
        var latest = history
            .OrderByDescending(item => item.Date)
            .Take(7)
            .Select(item => $"{DisplayDate(item.Date)}: {item.ConsumedMl}/{item.GoalMl} ml")
            .ToList();

        if (latest.Count == 0)
        {
            return GetString(Resource.String.screen_no_history);
        }

        return string.Join(System.Environment.NewLine, latest);
    }

    private string DisplayDate(string date)
    {
        return DateTime.TryParseExact(date, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out var day) ? day.ToString("d", AppLanguage.SelectedCulture) : date;
    }

    private string BuildMiniChart(string title, List<DailyHydrationRecord> records, int maxItems = 7)
    {
        var relevant = records
            .OrderByDescending(item => item.Date)
            .Take(maxItems)
            .OrderBy(item => item.Date)
            .ToList();

        if (relevant.Count == 0)
        {
            return string.Join(System.Environment.NewLine, title, GetString(Resource.String.screen_empty));
        }

        var maxValue = Math.Max(1, relevant.Max(item => Math.Max(item.ConsumedMl, item.GoalMl)));
        var lines = new List<string> { title };

        foreach (var item in relevant)
        {
            var label = DisplayDate(item.Date);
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

    private string BuildStreakTrendText(HydrationStats stats7, HydrationStats stats30)
    {
        var shortTrend = DescribeTrend(stats7.TrendMl);
        var longTrend = DescribeTrend(stats30.TrendMl);

        return string.Join(
            System.Environment.NewLine,
            [
                GetString(Resource.String.screen_streak_trend),
                FormatText(Resource.String.screen_goal_streak, stats30.CurrentStreak),
                FormatText(Resource.String.screen_trend_7, shortTrend),
                FormatText(Resource.String.screen_trend_30, longTrend)
            ]);
    }

    private string BuildDayPartText(DayPartStats stats)
    {
        var weakest = GetString(Resource.String.screen_morning);
        var weakestValue = stats.MorningMl;

        if (stats.NoonMl < weakestValue)
        {
            weakest = GetString(Resource.String.screen_midday);
            weakestValue = stats.NoonMl;
        }

        if (stats.EveningMl < weakestValue)
        {
            weakest = GetString(Resource.String.screen_evening);
        }

        return string.Join(
            System.Environment.NewLine,
            [
                GetString(Resource.String.screen_daily_distribution),
                FormatText(Resource.String.screen_morning_intake, stats.MorningMl),
                FormatText(Resource.String.screen_midday_intake, stats.NoonMl),
                FormatText(Resource.String.screen_evening_intake, stats.EveningMl),
                FormatText(Resource.String.screen_lowest_intake, weakest)
            ]);
    }

    private string DescribeTrend(int trendMl)
    {
        if (trendMl > 120)
        {
            return FormatText(Resource.String.screen_trend_up, trendMl);
        }

        if (trendMl < -120)
        {
            return FormatText(Resource.String.screen_trend_down, Math.Abs(trendMl));
        }

        return GetString(Resource.String.screen_stable);
    }
}
