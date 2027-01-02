namespace SCSTelemetryHub.Tray;

internal static class DiagnosticsSettings
{
    private static readonly string DataFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SCSTelemetryHub");
    private static readonly string Marker = Path.Combine(DataFolder, "diagnostics.enabled");
    public static string LogFolder => Path.Combine(DataFolder, "logs");
    public static bool Enabled => File.Exists(Marker);

    public static void SetEnabled(bool enabled)
    {
        if (enabled)
        {
            Directory.CreateDirectory(DataFolder);
            using var file = File.Open(Marker, FileMode.OpenOrCreate, FileAccess.Write, FileShare.ReadWrite);
        }
        else
        {
            File.Delete(Marker);
        }
    }
}
