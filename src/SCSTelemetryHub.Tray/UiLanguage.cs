using System.Globalization;
using System.Resources;
using SCSTelemetryHub.Core;

namespace SCSTelemetryHub.Tray;

internal static class UiLanguage
{
    private static readonly ResourceManager Resources = new("SCSTelemetryHub.Tray.Strings", typeof(UiLanguage).Assembly);
    public static string Preference { get; private set; } = "";

    public static void Initialize()
    {
        Preference = UiLanguagePreference.Read();
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(
            UiLanguagePreference.Resolve(Preference, CultureInfo.CurrentUICulture));
    }

    public static void Save(string language) => Preference = UiLanguagePreference.Save(language);

    public static string T(string key) =>
        Resources.GetString(key) ?? throw new MissingManifestResourceException($"Missing UI string: {key}");

    public static string T(string key, object value) =>
        string.Format(CultureInfo.CurrentCulture, T(key), value);

}
