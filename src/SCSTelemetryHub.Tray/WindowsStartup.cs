using Microsoft.Win32;
using System.Security;

namespace SCSTelemetryHub.Tray;

internal static class WindowsStartup
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "SCS Telemetry Hub";
    private static string Command =>
        $"\"{Path.Combine(AppContext.BaseDirectory, "SCSTelemetryHub.Tray.exe")}\" --start-with-windows";

    public static bool IsEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return IsRegistered(key);
    }

    public static void SetEnabled(bool enabled)
    {
        if (enabled)
        {
            if (Command.Length > 260)
                throw new PathTooLongException(UiLanguage.T("StartupPathTooLong"));

            using var key = Registry.CurrentUser.CreateSubKey(RunKey);
            key.SetValue(ValueName, Command, RegistryValueKind.String);
            return;
        }

        using var existing = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
        if (existing is not null && IsRegistered(existing))
            existing.DeleteValue(ValueName, throwOnMissingValue: false);
    }

    public static int ConfigureFromSetup(bool enabled)
    {
        try { SetEnabled(enabled); return 0; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
        {
            return 1;
        }
    }

    private static bool IsRegistered(RegistryKey? key) =>
        string.Equals(key?.GetValue(ValueName) as string, Command, StringComparison.OrdinalIgnoreCase);
}
