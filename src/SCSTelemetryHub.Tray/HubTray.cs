using System.ComponentModel;
using System.Diagnostics;
using System.Net.Http;
using System.Text.Json;

using static SCSTelemetryHub.Tray.UiLanguage;

namespace SCSTelemetryHub.Tray;

internal sealed class HubTray : ApplicationContext
{
    private readonly ServerProcess _server = new();
    private readonly Dictionary<int, string> _overrides = GameSupport.LoadOverrides();
    private readonly Dictionary<int, GameRow> _games = new();
    private readonly TrayWindow _window = new()
    {
        Text = "SCS Telemetry Hub",
        StartPosition = FormStartPosition.CenterScreen,
        ClientSize = new Size(565, 355),
        MinimumSize = new Size(510, 365),
        AutoScaleMode = AutoScaleMode.Dpi
    };
    private readonly NotifyIcon _icon;
    private readonly Icon _appIcon;
    private readonly ContextMenuStrip _menu = new();
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 2000 };
    private readonly Label _serverStatus = new() { AutoSize = true, Text = T("CheckingServer") };
    private readonly CheckBox _demo = new() { AutoSize = true, Text = T("DemoMode") };
    private readonly CheckBox _startup = new() { AutoSize = true, AutoCheck = false, Text = T("StartWithWindows") };
    private readonly Button _start = new() { AutoSize = true, Text = T("StartServer") };
    private readonly Button _stop = new() { AutoSize = true, Text = T("StopServer"), Enabled = false };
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

    public HubTray(bool startWithWindows)
    {
        using var iconStream = typeof(HubTray).Assembly.GetManifestResourceStream("SCSTelemetryHub.Tray.Icon")
            ?? throw new InvalidOperationException("The application icon is missing.");
        _appIcon = new Icon(iconStream, SystemInformation.SmallIconSize);
        _window.Icon = _appIcon;
        BuildWindow();
        _menu.Items.Add(T("ShowStatus"), null, (_, _) => ShowWindow());
        _menu.Items.Add(T("OpenDashboard"), null, (_, _) => OpenDashboard());
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.AddRange([_menuStart, _menuStop]);
        _menu.Items.Add(CreateLanguageMenu());
        _menu.Items.AddRange([_checkUpdates, _downloadUpdate]);
        _checkUpdates.Click += async (_, _) => await CheckUpdatesAsync(interactive: true);
        _downloadUpdate.Click += (_, _) => OpenUpdate();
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
        _icon.DoubleClick += (_, _) => ShowWindow();
        _icon.BalloonTipClicked += (_, _) => OpenUpdate();
        _window.SessionEnding += async () => await QuitAsync(unattended: true);
        _ = _window.Handle; // Restart Manager also needs a window when the tray starts hidden.
        _timer.Tick += async (_, _) => await RefreshAsync();
        DetectGames();
        _window.Shown += async (_, _) => await RefreshAsync();
        _timer.Start();
        Application.Idle += CheckUpdatesAtStartup;
        ShowAction(() => _startup.Checked = WindowsStartup.IsEnabled());
        if (startWithWindows)
            Application.Idle += StartAtSignIn;
        else
            ShowWindow();
    }

    private void StartAtSignIn(object? sender, EventArgs e)
    {
        Application.Idle -= StartAtSignIn;
        StartServer();
    }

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

    private void BuildWindow()
    {
        var layout = new TableLayoutPanel
        {
            AutoScroll = true,
            Dock = DockStyle.Fill,
            Padding = new Padding(14),
            ColumnCount = 1
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _window.Controls.Add(layout);

        var title = new Label
        {
            AutoSize = true,
            Text = "SCS Telemetry Hub",
            Font = new Font(_window.Font.FontFamily, 15, FontStyle.Bold)
        };
        layout.Controls.Add(title);
        layout.Controls.Add(_serverStatus);
        _start.Click += (_, _) => StartServer();
        _stop.Click += async (_, _) => await StopServerAsync();
        var open = new Button { AutoSize = true, Text = T("OpenDashboard") };
        open.Click += (_, _) => OpenDashboard();
        var copy = new Button { AutoSize = true, Text = T("CopyUrl") };
        copy.Click += (_, _) => ShowAction(() => Clipboard.SetText(ServerProcess.DashboardUrl));
        layout.Controls.Add(ButtonRow(_start, _stop, open, copy));
        layout.Controls.Add(_demo);
        _startup.Click += (_, _) => ShowAction(() =>
        {
            bool enabled = !_startup.Checked;
            WindowsStartup.SetEnabled(enabled);
            _startup.Checked = enabled;
        });
        layout.Controls.Add(_startup);

        foreach (var game in Game.All)
        {
            var status = new Label { AutoSize = true };
            var path = new Label { AutoEllipsis = true, Dock = DockStyle.Fill, Height = 20 };
            var install = new Button { AutoSize = true, Text = T("InstallPlugin") };
            install.Click += (_, _) => InstallPlugin(game);
            var browse = new Button { AutoSize = true, Text = T("Browse") };
            browse.Click += (_, _) => ChooseDirectory(game);
            _games.Add(game.Id, new GameRow(status, path, install));
            layout.Controls.Add(new Label { AutoSize = true, Text = game.Name, Margin = new Padding(3, 10, 3, 1) });
            layout.Controls.Add(status);
            layout.Controls.Add(path);
            layout.Controls.Add(ButtonRow(install, browse));
        }

        _window.FormClosing += (_, e) =>
        {
            if (e.CloseReason != CloseReason.UserClosing || _exiting) return;
            e.Cancel = true;
            _window.Hide();
        };
    }

    private static FlowLayoutPanel ButtonRow(params Control[] controls)
    {
        var row = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Margin = Padding.Empty
        };
        row.Controls.AddRange(controls);
        return row;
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
            _overrides.TryGetValue(game.Id, out string? chosen);
            _games[game.Id].Directory = game.IsInstalledAt(chosen) ? chosen : GameSupport.Detect(game);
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
            bool installed = GameSupport.Install(game, directory);
            ShowMessage(installed
                ? T("PluginInstalled", game.ShortName)
                : T("PluginUpToDate", game.ShortName));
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
            bool installed = row.Directory is { } directory && GameSupport.HasPlugin(game, directory);
            row.Path.Text = row.Directory ?? T("UnknownFolder");
            row.Install.Enabled = row.Directory is not null;
            row.Install.Text = installed ? T("UpdatePlugin") : T("InstallPlugin");
            row.Status.Text = DescribeGame(game, row.Directory, installed);
        }
    }

    private string DescribeGame(Game game, string? directory, bool installed)
    {
        if (_snapshot is { Connected: true, Simulated: false } sample && sample.Game == game.Id)
        {
            if (sample.Vehicle is null || sample.Vehicle.Value.ValueKind == System.Text.Json.JsonValueKind.Null)
                return T("WaitingForVehicle");
            return sample.Paused ? T("Paused") : T("LiveTelemetry");
        }

        if (directory is null) return T("GameNotFound");
        if (!installed) return T("MissingPlugin");
        if (!game.IsRunning()) return T("GameClosed");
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
            Application.Idle -= StartAtSignIn;
            Application.Idle -= CheckUpdatesAtStartup;
            _timer.Dispose();
            _icon.Dispose();
            _menu.Dispose();
            _window.Dispose();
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

    private sealed record GameRow(Label Status, Label Path, Button Install)
    {
        public string? Directory { get; set; }
    }
}
