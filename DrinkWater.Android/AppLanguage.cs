using Android.App;
using Android.Content;
using Android.Content.Res;
using Android.Runtime;
using Android.Widget;
using System.Globalization;

namespace DrinkWater.Android;

public static class AppLanguage
{
    private const string Preference = "app_language";
    private static volatile CultureInfo _selectedCulture = CultureInfo.GetCultureInfo("en-US");
    public static CultureInfo SelectedCulture => _selectedCulture;

    public static string Get(Context context)
    {
        var preferences = context.GetSharedPreferences(ReminderScheduler.Preferences, FileCreationMode.Private)!;
        try { return preferences.GetString(Preference, null) == "sk" ? "sk" : "en"; }
        catch (Java.Lang.ClassCastException) { return "en"; }
    }

    public static void Set(Context context, string language)
    {
        if (language is not ("en" or "sk")) throw new ArgumentOutOfRangeException(nameof(language));
        var preferences = context.GetSharedPreferences(ReminderScheduler.Preferences, FileCreationMode.Private)!;
        using var editor = preferences.Edit()!;
        editor.PutString(Preference, language);
        editor.Apply();
        ApplyCulture(context);
        using var localized = Wrap(context);
        CustomReminderScheduler.UpdateExistingChannel(localized);
    }

    internal static void ApplyCulture(Context context)
    {
        _selectedCulture = CultureInfo.GetCultureInfo(Get(context) == "sk" ? "sk-SK" : "en-US");
        CultureInfo.DefaultThreadCurrentCulture = _selectedCulture;
        CultureInfo.DefaultThreadCurrentUICulture = _selectedCulture;
        ApplyThreadCulture();
    }

    // A queued task can capture an execution context from before a language switch.
    internal static void ApplyThreadCulture()
    {
        var culture = _selectedCulture;
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
    }

    public static Context Wrap(Context context)
    {
        using var locale = Java.Util.Locale.ForLanguageTag(SelectedCulture.Name)!;
        using var configuration = new Configuration(context.Resources!.Configuration);
        configuration.SetLocale(locale);
        return context.CreateConfigurationContext(configuration)!;
    }

    internal static void BindSelector(RadioGroup selector, Action languageChanged)
    {
        var context = selector.Context!;
        selector.Check(Get(context) == "sk" ? Resource.Id.languageSk : Resource.Id.languageEn);
        void Select(string language)
        {
            if (language == Get(context)) return;
            Set(context, language);
            languageChanged();
        }
        selector.FindViewById<RadioButton>(Resource.Id.languageSk)!.Click += (_, _) => Select("sk");
        selector.FindViewById<RadioButton>(Resource.Id.languageEn)!.Click += (_, _) => Select("en");
    }
}

[Application]
public sealed class DrinkWaterApplication(IntPtr handle, JniHandleOwnership ownership) : Application(handle, ownership)
{
    public override void OnCreate()
    {
        base.OnCreate();
        AppLanguage.ApplyCulture(this);
    }
}

public abstract class LocalizedActivity : Activity
{
    private string? _languageAtCreation;

    protected override void AttachBaseContext(Context? newBase)
    {
        if (newBase is not null) _languageAtCreation = AppLanguage.Get(newBase);
        base.AttachBaseContext(newBase is null ? null : AppLanguage.Wrap(newBase));
        AppLanguage.ApplyThreadCulture();
    }

    protected override void OnResume()
    {
        base.OnResume();
        AppLanguage.ApplyThreadCulture();
        if (_languageAtCreation != AppLanguage.Get(this)) Recreate();
    }

    protected string FormatText(int resourceId, params object[] args) =>
        string.Format(AppLanguage.SelectedCulture, GetString(resourceId), args);
}
