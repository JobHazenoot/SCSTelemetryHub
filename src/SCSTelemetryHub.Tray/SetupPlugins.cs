using System.Text.Json;
using static SCSTelemetryHub.Tray.UiLanguage;

namespace SCSTelemetryHub.Tray;

internal static class SetupPlugins
{
    private static readonly string ReceiptFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SCSTelemetryHub", "setup-plugins.json");
    private static readonly string LegacyReceiptFile = Path.Combine(AppContext.BaseDirectory, "setup-plugins.json");

    // Exit codes used by the installer, without passing a file from the user process back to elevated setup.
    private enum InstallResult { Installed, UpToDate, NotFound, Skipped, Elevated, Conflict }

    internal sealed class PluginConflictException : IOException;

    private sealed record InstalledPlugin(int Game, string Directory, string DllHash, string? LicenseHash);

    public static int Install(string shortName)
    {
        if (!GameSupport.CanManagePlugins()) return (int)InstallResult.Elevated;
        var game = Array.Find(Game.All, candidate => candidate.ShortName == shortName);
        if (game is null) return (int)InstallResult.NotFound;

        try
        {
            var overrides = GameSupport.LoadOverrides();
            overrides.TryGetValue(game.Id, out var manualPath);
            var directory = game.IsInstalledAt(manualPath) ? manualPath : GameSupport.Detect(game);
            if (directory is null) return (int)InstallResult.NotFound;

            return (int)(Install(game, directory, replaceExisting: false, guardDestination: false)
                ? InstallResult.Installed : InstallResult.UpToDate);
        }
        catch (PluginConflictException) { return (int)InstallResult.Conflict; }
        catch (Exception ex) when (IsOperationError(ex)) { return (int)InstallResult.Skipped; }
    }

    public static bool InstallFromTray(Game game, string directory, bool replaceExisting = false)
    {
        bool standardUser = GameSupport.CanManagePlugins();
        if (!standardUser && !GameSupport.CanManagePluginsFromTray())
            throw new InvalidOperationException(T("PluginNeedsStandardUser"));

        return Install(game, directory, replaceExisting, guardDestination: !standardUser);
    }

    private static bool Install(Game game, string directory, bool replaceExisting, bool guardDestination)
    {
        if (!game.IsInstalledAt(directory))
            throw new InvalidOperationException(T("MissingGameFolder", game.ShortName));

        using var receiptLock = LockReceipts();
        var receipts = ReadReceipts();
        directory = Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));
        string dll = GameSupport.PluginPath(game, directory);
        string license = GameSupport.PluginLicensePath(game, directory);
        using var destination = guardDestination ? PluginDirectoryGuard.Open(game.PluginDirectory(directory), create: true) : null;
        if (guardDestination)
        {
            PluginDirectoryGuard.CheckFile(dll);
            PluginDirectoryGuard.CheckFile(license);
        }
        var receipt = receipts.Find(item => item.Game == game.Id &&
            string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(item.Directory)),
                directory, StringComparison.OrdinalIgnoreCase));
        bool writeLicense = !File.Exists(license) || Matches(license, receipt?.LicenseHash);
        bool installed = GameSupport.Install(game, directory, replaceExisting || !File.Exists(dll) ||
            Matches(dll, receipt?.DllHash), writeLicense);
        if (installed)
        {
            if (receipt is not null) receipts.Remove(receipt);
            receipts.Add(new(game.Id, directory, GameSupport.FileHash(dll),
                writeLicense ? GameSupport.FileHash(license) : null));
        }
        if (installed || (receipts.Count > 0 && !File.Exists(ReceiptFile)))
            SaveReceipts(receipts);
        return installed;
    }

    public static int Remove()
    {
        if (!GameSupport.CanManagePlugins()) return 1;
        return Remove(guardDestination: false);
    }

    public static int RemoveFromTray()
    {
        bool standardUser = GameSupport.CanManagePlugins();
        if (!standardUser && !GameSupport.CanManagePluginsFromTray())
            throw new InvalidOperationException(T("PluginNeedsStandardUser"));
        return Remove(guardDestination: !standardUser);
    }

    private static int Remove(bool guardDestination)
    {
        try
        {
            using var receiptLock = LockReceipts();
            var receipts = ReadReceipts();
            foreach (var receipt in receipts.ToArray())
            {
                var game = Array.Find(Game.All, candidate => candidate.Id == receipt.Game);
                if (game is null || !game.IsInstalledAt(receipt.Directory) ||
                    !Directory.Exists(game.PluginDirectory(receipt.Directory)))
                {
                    receipts.Remove(receipt);
                    continue;
                }

                string dll = GameSupport.PluginPath(game, receipt.Directory);
                string license = GameSupport.PluginLicensePath(game, receipt.Directory);
                using var destination = guardDestination
                    ? PluginDirectoryGuard.Open(game.PluginDirectory(receipt.Directory), create: false) : null;
                if (guardDestination)
                {
                    PluginDirectoryGuard.CheckFile(dll);
                    PluginDirectoryGuard.CheckFile(license);
                }
                bool ownedDll = Matches(dll, receipt.DllHash);
                bool ownedLicense = (!File.Exists(dll) || ownedDll) && Matches(license, receipt.LicenseHash);
                if (ownedDll || ownedLicense)
                {
                    if (game.IsRunning()) continue;
                    if (ownedDll) File.Delete(dll);
                    if (ownedLicense) File.Delete(license);
                }
                receipts.Remove(receipt);
            }
            SaveReceipts(receipts);
            return receipts.Count == 0 ? 0 : 1;
        }
        catch (Exception ex) when (IsOperationError(ex)) { return 1; }
    }

    private static FileStream LockReceipts()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(ReceiptFile)!);
        return File.Open(ReceiptFile + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
    }

    private static List<InstalledPlugin> ReadReceipts()
    {
        string path = File.Exists(ReceiptFile) ? ReceiptFile : LegacyReceiptFile;
        if (!File.Exists(path)) return [];
        try { return JsonSerializer.Deserialize<List<InstalledPlugin>>(File.ReadAllText(path)) ?? []; }
        catch (JsonException ex) { throw new IOException(T("InvalidPluginReceipt"), ex); }
    }

    private static void SaveReceipts(List<InstalledPlugin> receipts)
    {
        string temporary = ReceiptFile + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(receipts));
            File.Move(temporary, ReceiptFile, overwrite: true);
        }
        finally { File.Delete(temporary); }
    }

    private static bool Matches(string path, string? hash) =>
        hash is not null && File.Exists(path) && GameSupport.FileHash(path) == hash;

    private static bool IsOperationError(Exception ex) =>
        ex is IOException or UnauthorizedAccessException or InvalidOperationException or ArgumentException
            or System.Security.SecurityException;
}
