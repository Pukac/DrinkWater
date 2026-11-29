using Android.Content;
using System.Text.Json;

namespace DrinkWater.Android;

public sealed class CustomReminderStore(Context context)
{
    private readonly ISharedPreferences _prefs = context.GetSharedPreferences(ReminderScheduler.Preferences, FileCreationMode.Private)!;
    public const string StorageKey = AppStateStore.CustomRemindersKey;

    public List<CustomReminder> Load()
    {
        var reminders = JsonSerializer.Deserialize<List<CustomReminder>>(_prefs.GetString(StorageKey, "[]")!)
            ?? throw new InvalidDataException(DomainText.Get("ReminderReadFailed"));
        Validate(reminders);
        return reminders;
    }

    public void Save(List<CustomReminder> reminders)
    {
        Validate(reminders);
        if (!_prefs.Edit()!.PutString(StorageKey, JsonSerializer.Serialize(reminders))!.Commit())
            throw new IOException(DomainText.Get("ReminderWriteFailed"));
    }

    public static void Validate(List<CustomReminder> reminders) => CustomReminder.ValidateAll(reminders);
}
