using System.Globalization;
using System.Resources;

namespace DrinkWater.Android;

internal static class DomainText
{
    private static readonly ResourceManager Strings = new("DrinkWater.Android.DomainText", typeof(DomainText).Assembly);

    internal static string Get(string key, params object[] args)
    {
        var culture = CultureInfo.CurrentUICulture;
        var template = Strings.GetString(key, culture) ?? throw new InvalidOperationException($"Missing translation: {key}");
        return args.Length == 0 ? template : string.Format(culture, template, args);
    }
}
