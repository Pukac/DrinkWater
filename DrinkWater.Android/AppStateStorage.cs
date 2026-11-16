using Android.Content;

namespace DrinkWater.Android;

public static class AppStateStorage
{
    public static AppStateStore Open(ISharedPreferences preferences) => new(new AndroidPreferences(preferences));
    public static AppState Load(ISharedPreferences preferences) => Open(preferences).Load();
    public static AppState Update(ISharedPreferences preferences, Action<AppState> change) => Open(preferences).Update(change);

    private sealed class AndroidPreferences(ISharedPreferences preferences) : IStatePreferences
    {
        public bool Contains(string key) => preferences.Contains(key);
        public string? GetString(string key)
        {
            try { return preferences.GetString(key, null); }
            catch (Java.Lang.ClassCastException ex)
            {
                throw new InvalidDataException("Ulozena hodnota nema ocakavany typ.", ex);
            }
        }

        public void Commit(IReadOnlyDictionary<string, string?> changes)
        {
            using var editor = preferences.Edit() ?? throw new IOException("Ulozisko nie je dostupne.");
            foreach (var (key, value) in changes)
            {
                if (value is null) editor.Remove(key);
                else editor.PutString(key, value);
            }
            if (!editor.Commit()) throw new IOException("Udaje sa nepodarilo ulozit.");
        }
    }
}
