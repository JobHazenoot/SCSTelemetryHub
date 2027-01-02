using System.ComponentModel;
using System.Diagnostics;
using System.Net.Http;
using System.Text.Json;

using static SCSTelemetryHub.Tray.UiLanguage;

namespace SCSTelemetryHub.Tray;

internal sealed partial class HubTray : ApplicationContext
{
    private readonly ServerProcess _server = new();
    private readonly Dictionary<int, string> _overrides = GameSupport.LoadOverrides();
    private readonly Dictionary<int, GameRow> _games = new();
    private readonly TrayWindow _window = new()
    {
        Text = "SCS Telemetry Hub",
        StartPosition = FormStartPosition.CenterScreen,
        ClientSize = new Size(660, 680),
        MinimumSize = new Size(530, 380),
        AutoScaleMode = AutoScaleMode.Dpi
    };
    private readonly NotifyIcon _icon;
    private readonly Icon _appIcon;
    private readonly ContextMenuStrip _menu = new();
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 2000 };
    private readonly Label _serverStatus = new() { AutoSize = true, Text = T("CheckingServer") };
    private readonly CheckBox _demo = new() { AutoSize = true, Text = T("DemoMode"), FlatStyle = FlatStyle.System };
    private readonly CheckBox _startup = new() { AutoSize = true, AutoCheck = false, Text = T("StartWithWindows"), FlatStyle = FlatStyle.System };
    private readonly CheckBox _diagnostics = new() { AutoSize = true, AutoCheck = false,
        Text = T("EnableDiagnostics"), FlatStyle = FlatStyle.System, Checked = DiagnosticsSettings.Enabled };
    private readonly Button _start = ActionButton(T("StartServer"));
    private readonly Button _stop = ActionButton(T("StopServer"));
    private readonly ToolStripMenuItem _menuStart = new(T("StartServer"));
    private readonly ToolStripMenuItem _menuStop = new(T("StopServer")) { Enabled = false };
    private readonly ToolStripMenuItem _checkUpdates = new(T("CheckUpdates"));
    private readonly ToolStripMenuItem _downloadUpdate = new() { Visible = false };
    private AvailableUpdate? _update;
    private ServerSnapshot? _snapshot;
    private bool _refreshing;
    private bool _busy;
    private bool _exiting;
    private Task? _serverStop;

    public HubTray(bool startServer, bool startHidden, bool startDemo = false)
    {
        _demo.Checked = startDemo;
        using var iconStream = typeof(HubTray).Assembly.GetManifestResourceStream("SCSTelemetryHub.Tray.Icon")
            ?? throw new InvalidOperationException("The application icon is missing.");
        _appIcon = new Icon(iconStream);
        _window.Icon = _appIcon;
        BuildWindow();
        var showStatus = _menu.Items.Add(T("ShowStatus"), null, (_, _) => ShowWindow());
        _menu.Items.Add(T("OpenDashboard"), null, (_, _) => OpenDashboard());
        var gamesMenu = new ToolStripMenuItem(T("Games"));
        foreach (var game in Game.All) gamesMenu.DropDownItems.Add(_games[game.Id].MenuLaunch);
        _menu.Items.Add(gamesMenu);
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.AddRange([_menuStart, _menuStop]);
        _menu.Items.Add(CreateLanguageMenu());
        _menu.Items.AddRange([_checkUpdates, _downloadUpdate]);
        _checkUpdates.Click += async (_, _) => await CheckUpdatesAsync(interactive: true);
        _downloadUpdate.Click += (_, _) => OpenUpdate();
        var help = new ToolStripMenuItem(T("Help"));
        const string guides = ReleaseUpdates.RepositoryPage + "/blob/main/docs/";
        help.DropDownItems.Add(T("UserGuide"), null, (_, _) => OpenHelpLink(guides + "user-guide.md"));
        help.DropDownItems.Add(T("DashboardGuide"), null, (_, _) => OpenHelpLink(guides + "dashboard-guide.md"));
        help.DropDownItems.Add(T("GitHubReleases"), null, (_, _) => OpenHelpLink(ReleaseUpdates.ReleasesPage));
        help.DropDownItems.Add(T("RemoveManagedPlugins"), null, (_, _) => RemoveManagedPlugins());
        _menu.Items.Add(help);
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(T("Exit"), null, async (_, _) => await QuitAsync());
        _menuStart.Click += (_, _) => StartServer();
        _menuStop.Click += async (_, _) => await StopServerAsync();
        _icon = new NotifyIcon
        {
            Text = "SCS Telemetry Hub",
            Icon = _appIcon,
            ContextMenuStrip = _menu,
            Visible = true
        };
        _icon.MouseDoubleClick += (_, eventArgs) =>
        {
            if (eventArgs.Button == MouseButtons.Left)
                showStatus.PerformClick();
        };
        _icon.BalloonTipClicked += (_, _) => OpenUpdate();
        _window.SessionEnding += async () => await QuitAsync(unattended: true);
        _ = _window.Handle; // Restart Manager also needs a window when the tray starts hidden.
        _timer.Tick += async (_, _) => await RefreshAsync();
        DetectGames();
        _window.Shown += async (_, _) => await RefreshAsync();
        _timer.Start();
        Application.Idle += CheckUpdatesAtStartup;
        ShowAction(() => _startup.Checked = WindowsStartup.IsEnabled());
        if (startServer)
            Application.Idle += StartWhenReady;
        if (!startHidden)
            ShowWindow();
    }

    private void StartWhenReady(object? sender, EventArgs e)
    {
        Application.Idle -= StartWhenReady;
        StartServer();
    }

    private void OpenDiagnosticsFolder() => ShowAction(() =>
    {
        Directory.CreateDirectory(DiagnosticsSettings.LogFolder);
        Process.Start(new ProcessStartInfo(DiagnosticsSettings.LogFolder) { UseShellExecute = true })?.Dispose();
    });

    private async void CheckUpdatesAtStartup(object? sender, EventArgs e)
    {
        Application.Idle -= CheckUpdatesAtStartup;
        await CheckUpdatesAsync(interactive: false);
    }

    private async Task CheckUpdatesAsync(bool interactive)
    {
        if (!_checkUpdates.Enabled || _exiting) return;
        _checkUpdates.Enabled = false;
        try
        {
            var installed = ReleaseUpdates.InstalledVersion;
            _update = await ReleaseUpdates.CheckAsync(installed);
            if (_exiting) return;

            _downloadUpdate.Visible = _update is not null;
            if (_update is { } update)
            {
                _downloadUpdate.Text = T("DownloadUpdate", update.Version);
                if (!interactive)
                    _icon.ShowBalloonTip(5000, "SCS Telemetry Hub", T("UpdateAvailable", update.Version), ToolTipIcon.Info);
                else
                {
                    if (!_window.Visible) ShowWindow();
                    if (MessageBox.Show(_window, T("UpdatePrompt", update.Version), "SCS Telemetry Hub",
                            MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                        OpenUpdate();
                }
            }
            else if (interactive)
                ShowMessage(T("NoUpdate", installed.ToString(3)));
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or OperationCanceledException)
        {
            if (interactive && !_exiting) ShowMessage(T("UpdateCheckFailed"));
        }
        finally
        {
            if (!_exiting) _checkUpdates.Enabled = true;
        }
    }

    private void OpenUpdate()
    {
        if (_update is { } update)
            ShowAction(() => Process.Start(new ProcessStartInfo(update.Download.AbsoluteUri)
                { UseShellExecute = true })?.Dispose());
    }

    private void OpenHelpLink(string url) => ShowAction(() => Process.Start(
        new ProcessStartInfo(url) { UseShellExecute = true })?.Dispose());

    private ToolStripMenuItem CreateLanguageMenu()
    {
        var menu = new ToolStripMenuItem(T("Language"));
        AddChoice(T("WindowsLanguage"), "");
        AddChoice("English", "en");
        AddChoice("Nederlands", "nl");
        return menu;

        void AddChoice(string label, string language)
        {
            var item = new ToolStripMenuItem(label)
            {
                Checked = UiLanguage.Preference == language,
                Tag = language
            };
            item.Click += (_, _) => ShowAction(() =>
            {
                if (UiLanguage.Preference == language) return;
                UiLanguage.Save(language);
                foreach (ToolStripMenuItem choice in menu.DropDownItems)
                    choice.Checked = (string?)choice.Tag == UiLanguage.Preference;
                ShowMessage(T("LanguageSaved"));
            });
            menu.DropDownItems.Add(item);
        }
    }

    private void ShowWindow()
    {
        _window.Show();
        if (_window.WindowState == FormWindowState.Minimized)
            _window.WindowState = FormWindowState.Normal;
        _window.Activate();
    }

    private void DetectGames()
    {
        foreach (var game in Game.All)
        {
            var row = _games[game.Id];
            _overrides.TryGetValue(game.Id, out string? chosen);
            string? steamDirectory = GameSupport.Detect(game);
            string? directory = game.IsInstalledAt(chosen) ? chosen : steamDirectory;
            row.UseSteam = directory is not null && steamDirectory is not null &&
                string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory)),
                    Path.TrimEndingDirectorySeparator(Path.GetFullPath(steamDirectory)), StringComparison.OrdinalIgnoreCase);
            if (row.Directory != directory || row.Icon.Image is null)
            {
                var previous = row.Icon.Image;
                row.Icon.Image = row.MenuLaunch.Image = GameSupport.ReadGameIcon(game, directory) ?? SystemIcons.Application.ToBitmap();
                previous?.Dispose();
            }
            row.Directory = directory;
            row.Path.Text = directory is null ? T("UnknownFolder") : Path.GetFullPath(directory);
            _toolTip.SetToolTip(row.Path, row.Path.Text);
        }
        RenderStatus();
    }

    private void ChooseDirectory(Game game)
    {
        using var picker = new FolderBrowserDialog
        {
            Description = T("ChooseGameFolder", game.Name),
            UseDescriptionForTitle = true,
            SelectedPath = _games[game.Id].Directory ?? "",
            ShowNewFolderButton = false
        };
        if (picker.ShowDialog(_window) != DialogResult.OK) return;
        if (!game.IsInstalledAt(picker.SelectedPath))
        {
            ShowMessage(T("GameExeMissing", Path.Combine("bin", "win_x64", game.Executable + ".exe")));
            return;
        }

        _overrides[game.Id] = picker.SelectedPath;
        ShowAction(() => GameSupport.SaveOverrides(_overrides));
        DetectGames();
    }

    private void InstallPlugin(Game game)
    {
        if (_games[game.Id].Directory is not { } directory) return;
        ShowAction(() =>
        {
            bool installed;
            try { installed = SetupPlugins.InstallFromTray(game, directory); }
            catch (SetupPlugins.PluginConflictException)
            {
                if (MessageBox.Show(_window, T("ReplaceExistingPlugin", game.ShortName), "SCS Telemetry Hub",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                    return;
                installed = SetupPlugins.InstallFromTray(game, directory, replaceExisting: true);
            }
            ShowMessage(installed
                ? T("PluginInstalled", game.ShortName)
                : T("PluginUpToDate", game.ShortName));
        });
        RenderStatus();
    }

    private void RemoveManagedPlugins()
    {
        if (MessageBox.Show(_window, T("ConfirmRemovePlugins"), "SCS Telemetry Hub",
            MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            return;

        ShowAction(() =>
        {
            ShowMessage(T(SetupPlugins.RemoveFromTray() == 0 ? "ManagedPluginsRemoved" : "ManagedPluginsNotRemoved"));
        });
        RenderStatus();
    }

    private void LaunchGame(Game game)
    {
        var row = _games[game.Id];
        if (_exiting || row.Directory is not { } directory || row.LaunchUntil > Environment.TickCount64 || game.IsRunning()) return;
        ShowAction(() =>
        {
            Process.Start(GameSupport.GameStartInfo(game, directory, row.UseSteam))?.Dispose();
            row.LaunchUntil = Environment.TickCount64 + 8000;
        });
        RenderStatus();
    }

    private void StartServer()
    {
        if (_busy || _exiting) return;
        ShowAction(() => _server.Start(_demo.Checked));
        RenderStatus();
        _ = RefreshAsync();
    }

    private async Task StopServerAsync()
    {
        if (_busy || _exiting) return;
        _busy = true;
        RenderStatus();
        try { await (_serverStop = _server.StopAsync()); }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or Win32Exception)
        {
            ShowMessage(ex.Message);
        }
        finally
        {
            _serverStop = null;
            _busy = false;
        }
        await RefreshAsync();
    }

    private async Task RefreshAsync()
    {
        if (_refreshing || _busy || _exiting) return;
        _refreshing = true;
        try
        {
            var sample = await _server.ReadSnapshotAsync();
            if (_busy || _exiting) return;
            _server.ReadExit();
            _snapshot = sample;
            RenderStatus();
        }
        finally
        {
            _refreshing = false;
        }
    }

    private void RenderStatus()
    {
        bool owned = _server.IsOwned;
        _serverStatus.Text = (_busy, owned, _snapshot) switch
        {
            (true, _, _) => T("Stopping"),
            (_, true, null) => T("Starting"),
            (_, true, { Simulated: true }) => T("ServerDemo"),
            (_, true, _) => T("ServerLive"),
            (_, false, { Simulated: true }) => T("ExternalDemo"),
            (_, false, not null) => T("ExternalLive"),
            _ => _server.ExitMessage?.Split(Environment.NewLine)[0] ?? T("ServerStopped")
        };
        _start.Enabled = _menuStart.Enabled = !_busy && !owned && _snapshot is null;
        _stop.Enabled = _menuStop.Enabled = !_busy && owned;
        _demo.Enabled = _start.Enabled;

        foreach (var game in Game.All)
        {
            var row = _games[game.Id];
            bool running = game.IsRunning();
            if (running) row.LaunchUntil = 0;
            bool launching = row.LaunchUntil > Environment.TickCount64;
            bool installed = row.Directory is { } directory && GameSupport.HasPlugin(game, directory);
            row.Launch.Enabled = row.MenuLaunch.Enabled = row.Directory is not null && !running && !launching;
            row.Install.Enabled = row.Directory is not null;
            row.Install.Text = installed ? T("UpdatePlugin") : T("InstallPlugin");
            row.Status.Text = launching ? T("LaunchingGame", game.ShortName) : DescribeGame(game, row.Directory, installed, running);
        }
    }

    private string DescribeGame(Game game, string? directory, bool installed, bool running)
    {
        if (_snapshot is { Connected: true, Simulated: false } sample && sample.Game == game.Id)
        {
            if (sample.Vehicle is null || sample.Vehicle.Value.ValueKind == System.Text.Json.JsonValueKind.Null)
                return T("WaitingForVehicle");
            return sample.Paused ? T("Paused") : T("LiveTelemetry");
        }

        if (directory is null) return T("GameNotFound");
        if (!installed) return T("MissingPlugin");
        if (!running) return T("GameClosed");
        if (_snapshot is null) return T("GameWithoutServer");
        if (_snapshot.Simulated) return T("GameWithDemo");
        return T("GameWithoutTelemetry");
    }

    private void OpenDashboard() => ShowAction(() =>
    {
        if (_snapshot is null || _busy)
        {
            ShowWindow();
            ShowMessage(_busy ? T("Stopping") :
                _server.IsOwned ? T("WaitForServer") :
                _server.ExitMessage ?? T("StartFirst"));
            return;
        }
        Process.Start(new ProcessStartInfo(ServerProcess.DashboardUrl) { UseShellExecute = true })?.Dispose();
    });

    private void ShowAction(Action action)
    {
        try { action(); }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException)
        {
            ShowMessage(T("AccessDenied"));
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or Win32Exception
            or System.Runtime.InteropServices.ExternalException)
        {
            ShowMessage(ex.Message);
        }
    }

    private void ShowMessage(string text)
    {
        if (!_window.Visible) ShowWindow();
        MessageBox.Show(_window, text, "SCS Telemetry Hub", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private async Task QuitAsync(bool unattended = false)
    {
        if (_exiting) return;
        _exiting = true;
        _timer.Stop();
        try { await (_serverStop ?? _server.StopAsync()); }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or Win32Exception)
        {
            if (!unattended) ShowMessage(ex.Message);
        }
        finally { ExitThread(); }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Application.Idle -= StartWhenReady;
            Application.Idle -= CheckUpdatesAtStartup;
            _timer.Dispose();
            _icon.Dispose();
            _toolTip.Dispose();
            foreach (var row in _games.Values) row.Icon.Image?.Dispose();
            _menu.Dispose();
            _window.Dispose();
            _headerImage?.Dispose();
            _titleFont?.Dispose();
            _headingFont?.Dispose();
            _appIcon.Dispose();
            _server.Dispose();
        }
        base.Dispose(disposing);
    }

    private sealed class TrayWindow : Form
    {
        private const int WmEndSession = 0x0016;
        public event Action? SessionEnding;

        protected override void WndProc(ref Message message)
        {
            if (message.Msg == WmEndSession && message.WParam != IntPtr.Zero)
            {
                SessionEnding?.Invoke();
                return;
            }

            base.WndProc(ref message);
        }
    }

    private sealed record GameRow(Label Status, Label Path, Button Install, Button Launch, ToolStripMenuItem MenuLaunch, PictureBox Icon)
    {
        public string? Directory { get; set; }
        public bool UseSteam { get; set; }
        public long LaunchUntil { get; set; }
    }
}
