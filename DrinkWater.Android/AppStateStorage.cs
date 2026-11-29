using Android.Content;

namespace DrinkWater.Android;

public static class AppStateStorage
{
    public static AppStateStore Open(ISharedPreferences preferences) => new(new AndroidPreferences(preferences));
    public static AppState Load(ISharedPreferences preferences) => Open(preferences).Load();

    private sealed class AndroidPreferences(ISharedPreferences preferences) : IStatePreferences
    {
        public bool Contains(string key) => preferences.Contains(key);
        public string? GetString(string key)
        {
            try { return preferences.GetString(key, null); }
            catch (Java.Lang.ClassCastException ex)
            {
                throw new InvalidDataException(DomainText.Get("StorageType"), ex);
            }
        }

        public void Commit(IReadOnlyDictionary<string, string?> changes)
        {
            using var editor = preferences.Edit() ?? throw new IOException(DomainText.Get("StorageUnavailable"));
            foreach (var (key, value) in changes)
            {
                if (value is null) editor.Remove(key);
                else editor.PutString(key, value);
            }
            if (!editor.Commit()) throw new IOException(DomainText.Get("StorageWriteFailed"));
        }
    }
}
