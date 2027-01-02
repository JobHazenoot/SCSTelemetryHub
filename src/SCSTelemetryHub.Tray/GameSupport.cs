using System.Diagnostics;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Win32;

using static SCSTelemetryHub.Tray.UiLanguage;

namespace SCSTelemetryHub.Tray;

internal sealed record Game(int Id, string ShortName, string Name, string SteamId, string Executable)
{
    public static readonly Game[] All =
    [
        new(1, "ETS2", "Euro Truck Simulator 2", "227300", "eurotrucks2"),
        new(2, "ATS", "American Truck Simulator", "270880", "amtrucks")
    ];

    public bool IsInstalledAt(string? directory) => directory is not null &&
        File.Exists(ExecutablePath(directory));

    public string ExecutablePath(string directory) => Path.Combine(directory, "bin", "win_x64", Executable + ".exe");

    public bool IsRunning()
    {
        var processes = Process.GetProcessesByName(Executable);
        foreach (var process in processes)
            process.Dispose();
        return processes.Length > 0;
    }

    public string PluginDirectory(string directory) => Path.Combine(directory, "bin", "win_x64", "plugins");
}

internal static partial class GameSupport
{
    private const string DllName = "scs-telemetry-hub.dll";
    private const string SourceLicenseName = "scs-sdk-license.txt";
    private const string InstalledLicenseName = "scs-telemetry-hub-sdk-license.txt";
    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SCSTelemetryHub", "games.json");

    public static Dictionary<int, string> LoadOverrides()
    {
        try
        {
            return File.Exists(SettingsPath)
                ? JsonSerializer.Deserialize<Dictionary<int, string>>(File.ReadAllText(SettingsPath)) ?? []
                : [];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return [];
        }
    }

    public static void SaveOverrides(Dictionary<int, string> paths)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath, JsonSerializer.Serialize(paths));
    }

    public static string? Detect(Game game)
    {
        foreach (var library in SteamLibraries())
        {
            string apps = Path.Combine(library, "steamapps");
            string? manifest = ReadText(Path.Combine(apps, $"appmanifest_{game.SteamId}.acf"));
            string? installDir = manifest is null ? null : ManifestDirectory().Match(manifest).Groups[1].Value;
            if (!string.IsNullOrEmpty(installDir) && Path.GetFileName(installDir) == installDir)
            {
                string path = Path.Combine(apps, "common", installDir);
                if (game.IsInstalledAt(path))
                    return path;
            }

            string fallback = Path.Combine(apps, "common", game.Name);
            if (game.IsInstalledAt(fallback))
                return fallback;
        }
        return null;
    }

    private static IEnumerable<string> SteamLibraries()
    {
        using var userSteam = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
        using var machineSteam = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Valve\Steam");
        string?[] roots =
        [
            userSteam?.GetValue("SteamPath") as string,
            machineSteam?.GetValue("InstallPath") as string,
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam")
        ];

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var root in roots)
        {
            if (string.IsNullOrWhiteSpace(root) || !Directory.Exists(root) || !seen.Add(root))
                continue;

            yield return root;
            var config = ReadText(Path.Combine(root, "steamapps", "libraryfolders.vdf"));
            if (config is null) continue;

            foreach (Match match in LibraryPath().Matches(config))
            {
                string library = match.Groups[1].Value.Replace(@"\\", @"\", StringComparison.Ordinal);
                if (Directory.Exists(library) && seen.Add(library))
                    yield return library;
            }
        }
    }

    private static string? ReadText(string path)
    {
        try { return File.Exists(path) ? File.ReadAllText(path) : null; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
    }

    public static bool HasPlugin(Game game, string directory) =>
        File.Exists(PluginPath(game, directory));

    public static ProcessStartInfo GameStartInfo(Game game, string directory, bool useSteam)
    {
        if (!game.IsInstalledAt(directory))
            throw new InvalidOperationException(T("MissingGameFolder", game.ShortName));

        if (useSteam)
            return new ProcessStartInfo($"steam://rungameid/{game.SteamId}") { UseShellExecute = true };

        string executable = game.ExecutablePath(directory);
        return new ProcessStartInfo(executable) { WorkingDirectory = Path.GetDirectoryName(executable)! };
    }

    public static Bitmap? ReadGameIcon(Game game, string? directory)
    {
        if (directory is null) return null;
        try
        {
            using var icon = Icon.ExtractAssociatedIcon(game.ExecutablePath(directory));
            return icon?.ToBitmap();
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException or
            System.Runtime.InteropServices.ExternalException)
        {
            return null;
        }
    }

    public static string PluginPath(Game game, string directory) => Path.Combine(game.PluginDirectory(directory), DllName);

    public static string PluginLicensePath(Game game, string directory) =>
        Path.Combine(game.PluginDirectory(directory), InstalledLicenseName);

    public static bool CanManagePlugins()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return !identity.IsSystem && !new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }

    public static bool CanManagePluginsFromTray()
    {
        using var identity = WindowsIdentity.GetCurrent();
        if (identity.IsSystem) return false;
        if (!new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator)) return true;

        using var policy = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System");
        return Environment.UserInteractive && policy?.GetValue("EnableLUA") is 0;
    }

    internal static bool Install(Game game, string directory, bool mayOverwrite, bool writeLicense)
    {
        if (!game.IsInstalledAt(directory))
            throw new InvalidOperationException(T("MissingGameFolder", game.ShortName));

        var source = FindPluginDirectory() ??
            throw new InvalidOperationException(T("MissingPluginBuild"));

        string destination = game.PluginDirectory(directory);
        string sourceDll = Path.Combine(source, DllName);
        string targetDll = PluginPath(game, directory);
        if (File.Exists(targetDll) && ComputeHash(sourceDll).SequenceEqual(ComputeHash(targetDll)))
            return false;
        if (!mayOverwrite)
            throw new SetupPlugins.PluginConflictException();

        if (game.IsRunning())
            throw new InvalidOperationException(T("CloseGame", game.ShortName));

        Directory.CreateDirectory(destination);
        if (writeLicense)
            ReplacePluginFile(Path.Combine(source, SourceLicenseName), PluginLicensePath(game, directory));
        ReplacePluginFile(sourceDll, targetDll);
        return true;
    }

    private static void ReplacePluginFile(string source, string destination)
    {
        string temporaryFile = Path.Combine(Path.GetDirectoryName(destination)!, $".{Guid.NewGuid():N}.tmp");
        try
        {
            File.Copy(source, temporaryFile);
            File.Move(temporaryFile, destination, overwrite: true);
        }
        finally
        {
            File.Delete(temporaryFile);
        }
    }

    private static byte[] ComputeHash(string file)
    {
        using var stream = File.OpenRead(file);
        return SHA256.HashData(stream);
    }

    public static string FileHash(string file) => Convert.ToHexString(ComputeHash(file));

    private static string? FindPluginDirectory()
    {
        string bundled = Path.Combine(AppContext.BaseDirectory, "plugin");
        if (HasPluginFiles(bundled))
            return bundled;

        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            string build = Path.Combine(directory.FullName, "out", "build", "windows-x64",
                "native", "SCSTelemetryHub.Plugin", "Release");
            if (HasPluginFiles(build))
                return build;
        }
        return null;
    }

    private static bool HasPluginFiles(string directory) =>
        File.Exists(Path.Combine(directory, DllName)) && File.Exists(Path.Combine(directory, SourceLicenseName));

    [GeneratedRegex(@"(?im)^\s*""(?:path|\d+)""[ \t]+""([^""]+)""")]
    private static partial Regex LibraryPath();

    [GeneratedRegex(@"(?im)^\s*""installdir""[ \t]+""([^""]+)""")]
    private static partial Regex ManifestDirectory();
}
