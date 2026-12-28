using System.Globalization;

namespace SCSTelemetryHub.Core;

public static class UiLanguagePreference
{
    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SCSTelemetryHub", "language.txt");

    public static string Read()
    {
        try { return Normalize(File.ReadAllText(SettingsPath).Trim()); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return ""; }
    }

    public static string Save(string language)
    {
        string preference = Normalize(language);
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath, preference);
        return preference;
    }

    public static string Resolve(string preference, CultureInfo systemLanguage) =>
        Normalize(preference) switch
        {
            "nl" => "nl",
            "en" => "en",
            _ => systemLanguage.TwoLetterISOLanguageName == "nl" ? "nl" : "en"
        };

    private static string Normalize(string language) => language is "en" or "nl" ? language : "";
}
