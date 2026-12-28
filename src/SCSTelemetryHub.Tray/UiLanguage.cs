using System.Globalization;
using System.Resources;

namespace SCSTelemetryHub.Tray;

internal static class UiLanguage
{
    private static readonly ResourceManager Resources = new("SCSTelemetryHub.Tray.Strings", typeof(UiLanguage).Assembly);
    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SCSTelemetryHub", "language.txt");

    public static string Preference { get; private set; } = "";

    public static void Initialize()
    {
        try
        {
            if (File.Exists(SettingsPath))
                Preference = Normalize(File.ReadAllText(SettingsPath).Trim());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Preference = "";
        }

        if (Preference.Length != 0)
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(Preference);
    }

    public static void Save(string language)
    {
        string preference = Normalize(language);
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath, preference);
        Preference = preference;
    }

    public static string T(string key) =>
        Resources.GetString(key) ?? throw new MissingManifestResourceException($"Missing UI string: {key}");

    public static string T(string key, object value) =>
        string.Format(CultureInfo.CurrentCulture, T(key), value);

    private static string Normalize(string language) => language is "en" or "nl" ? language : "";
}
