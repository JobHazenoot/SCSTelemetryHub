using System.Globalization;
using System.Text;
using System.Text.Json;
using static SCSTelemetryHub.Tray.UiLanguage;

namespace SCSTelemetryHub.Tray;

internal static class SetupPlugins
{
    private static readonly string ReceiptFile = Path.Combine(AppContext.BaseDirectory, "setup-plugins.json");

    private sealed record InstalledPlugin(int Game, string Directory, string DllHash, string? LicenseHash);

    public static int Install(string report, string language)
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language == "nl" ? "nl" : "en");
        var messages = new List<string>();
        try
        {
            var receipts = ReadReceipts();
            var overrides = GameSupport.LoadOverrides();
            foreach (var game in Game.All)
            {
                try
                {
                    overrides.TryGetValue(game.Id, out var manualPath);
                    var directory = game.IsInstalledAt(manualPath) ? manualPath : GameSupport.Detect(game);
                    if (directory is null)
                    {
                        messages.Add(T("SetupNotFound", game.ShortName));
                        continue;
                    }

                    string dll = GameSupport.PluginPath(game, directory);
                    string license = GameSupport.PluginLicensePath(game, directory);
                    var receipt = receipts.Find(item => item.Game == game.Id &&
                        string.Equals(item.Directory, directory, StringComparison.OrdinalIgnoreCase));
                    bool ownsDll = !File.Exists(dll) || Matches(dll, receipt?.DllHash);
                    bool ownsLicense = !File.Exists(license) || Matches(license, receipt?.LicenseHash);
                    bool installed = GameSupport.Install(game, directory);
                    if (installed && ownsDll)
                    {
                        if (receipt is not null) receipts.Remove(receipt);
                        receipts.Add(new(game.Id, directory, GameSupport.FileHash(dll),
                            ownsLicense ? GameSupport.FileHash(license) : null));
                        SaveReceipts(receipts);
                    }

                    messages.Add(T(installed ? "SetupInstalled" : "SetupUpToDate", game.ShortName));
                }
                catch (Exception ex) when (IsOperationError(ex))
                {
                    messages.Add(T("SetupSkipped", game.ShortName) + " " + ex.Message);
                }
            }
        }
        catch (Exception ex) when (IsOperationError(ex))
        {
            messages.Add(ex.Message);
        }

        try
        {
            File.WriteAllLines(report, messages, Encoding.UTF8);
            return 0;
        }
        catch (Exception ex) when (IsOperationError(ex)) { return 1; }
    }

    public static int Remove()
    {
        try
        {
            var receipts = ReadReceipts();
            foreach (var receipt in receipts.ToArray())
            {
                var game = Array.Find(Game.All, candidate => candidate.Id == receipt.Game);
                if (game is null || !game.IsInstalledAt(receipt.Directory))
                {
                    receipts.Remove(receipt);
                    continue;
                }

                string dll = GameSupport.PluginPath(game, receipt.Directory);
                string license = GameSupport.PluginLicensePath(game, receipt.Directory);
                if (Matches(dll, receipt.DllHash))
                {
                    if (game.IsRunning()) continue;
                    File.Delete(dll);
                    if (Matches(license, receipt.LicenseHash)) File.Delete(license);
                }
                receipts.Remove(receipt);
            }
            if (receipts.Count == 0) File.Delete(ReceiptFile);
            else SaveReceipts(receipts);
            return receipts.Count == 0 ? 0 : 1;
        }
        catch (Exception ex) when (IsOperationError(ex)) { return 1; }
    }

    private static List<InstalledPlugin> ReadReceipts() => File.Exists(ReceiptFile)
        ? JsonSerializer.Deserialize<List<InstalledPlugin>>(File.ReadAllText(ReceiptFile)) ?? [] : [];

    private static void SaveReceipts(List<InstalledPlugin> receipts)
    {
        string temporary = ReceiptFile + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(receipts));
        File.Move(temporary, ReceiptFile, overwrite: true);
    }

    private static bool Matches(string path, string? hash) =>
        hash is not null && File.Exists(path) && GameSupport.FileHash(path) == hash;

    private static bool IsOperationError(Exception ex) =>
        ex is IOException or UnauthorizedAccessException or InvalidOperationException or JsonException or ArgumentException;
}
