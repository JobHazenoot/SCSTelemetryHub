using System.ComponentModel;
using System.Diagnostics;

namespace SCSTelemetryHub.Tray;

internal sealed class HubTray : ApplicationContext
{
    private readonly ServerProcess _server = new();
    private readonly Dictionary<int, string> _overrides = GameSupport.LoadOverrides();
    private readonly Dictionary<int, GameRow> _games = new();
    private readonly Form _window = new()
    {
        Text = "SCS Telemetry Hub",
        Icon = SystemIcons.Application,
        StartPosition = FormStartPosition.CenterScreen,
        ClientSize = new Size(565, 355),
        MinimumSize = new Size(510, 365),
        AutoScaleMode = AutoScaleMode.Dpi
    };
    private readonly NotifyIcon _icon;
    private readonly ContextMenuStrip _menu = new();
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 2000 };
    private readonly Label _serverStatus = new() { AutoSize = true, Text = "Server controleren…" };
    private readonly CheckBox _demo = new() { AutoSize = true, Text = "Start in demomodus" };
    private readonly Button _start = new() { AutoSize = true, Text = "Server starten" };
    private readonly Button _stop = new() { AutoSize = true, Text = "Server stoppen", Enabled = false };
    private readonly ToolStripMenuItem _menuStart = new("Server starten");
    private readonly ToolStripMenuItem _menuStop = new("Server stoppen") { Enabled = false };
    private ServerSnapshot? _snapshot;
    private bool _refreshing;
    private bool _busy;
    private bool _exiting;

    public HubTray()
    {
        BuildWindow();
        _menu.Items.Add("Status tonen", null, (_, _) => ShowWindow());
        _menu.Items.Add("Dashboard openen", null, (_, _) => OpenDashboard());
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.AddRange([_menuStart, _menuStop]);
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add("Afsluiten", null, async (_, _) => await QuitAsync());
        _menuStart.Click += (_, _) => StartServer();
        _menuStop.Click += async (_, _) => await StopServerAsync();
        _icon = new NotifyIcon
        {
            Text = "SCS Telemetry Hub",
            Icon = SystemIcons.Application,
            ContextMenuStrip = _menu,
            Visible = true
        };
        _icon.DoubleClick += (_, _) => ShowWindow();
        _timer.Tick += async (_, _) => await RefreshAsync();
        DetectGames();
        _window.Shown += async (_, _) => await RefreshAsync();
        _timer.Start();
        ShowWindow();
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
        var open = new Button { AutoSize = true, Text = "Dashboard openen" };
        open.Click += (_, _) => OpenDashboard();
        var copy = new Button { AutoSize = true, Text = "URL kopiëren" };
        copy.Click += (_, _) => ShowAction(() => Clipboard.SetText(ServerProcess.DashboardUrl));
        layout.Controls.Add(ButtonRow(_start, _stop, open, copy));
        layout.Controls.Add(_demo);

        foreach (var game in Game.All)
        {
            var status = new Label { AutoSize = true };
            var path = new Label { AutoEllipsis = true, Dock = DockStyle.Fill, Height = 20 };
            var install = new Button { AutoSize = true, Text = "Plugin installeren" };
            install.Click += (_, _) => InstallPlugin(game);
            var browse = new Button { AutoSize = true, Text = "Map kiezen…" };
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
            Description = $"Kies de hoofdmap van {game.Name}",
            UseDescriptionForTitle = true,
            SelectedPath = _games[game.Id].Directory ?? "",
            ShowNewFolderButton = false
        };
        if (picker.ShowDialog(_window) != DialogResult.OK) return;
        if (!game.IsInstalledAt(picker.SelectedPath))
        {
            ShowMessage($"In deze map is bin\\win_x64\\{game.Executable}.exe niet gevonden.");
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
                ? $"Plugin geïnstalleerd voor {game.ShortName}. Start het spel om verbinding te maken."
                : $"Voor {game.ShortName} is deze pluginversie al geïnstalleerd.");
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
        try { await _server.StopAsync(); }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or Win32Exception)
        {
            ShowMessage(ex.Message);
        }
        finally
        {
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
            (true, _, _) => "Server stoppen…",
            (_, true, null) => "Server starten…",
            (_, true, { Simulated: true }) => "Server actief · demomodus",
            (_, true, _) => "Server actief · live",
            (_, false, { Simulated: true }) => "Server draait buiten het systeemvak · demomodus",
            (_, false, not null) => "Server draait buiten het systeemvak",
            _ => _server.ExitMessage?.Split(Environment.NewLine)[0] ?? "Server gestopt"
        };
        _start.Enabled = _menuStart.Enabled = !_busy && !owned && _snapshot is null;
        _stop.Enabled = _menuStop.Enabled = !_busy && owned;
        _demo.Enabled = _start.Enabled;

        foreach (var game in Game.All)
        {
            var row = _games[game.Id];
            bool installed = row.Directory is { } directory && GameSupport.HasPlugin(game, directory);
            row.Path.Text = row.Directory ?? "Installatiemap onbekend";
            row.Install.Enabled = row.Directory is not null;
            row.Install.Text = installed ? "Plugin bijwerken" : "Plugin installeren";
            row.Status.Text = DescribeGame(game, row.Directory, installed);
        }
    }

    private string DescribeGame(Game game, string? directory, bool installed)
    {
        if (_snapshot is { Connected: true, Simulated: false } sample && sample.Game == game.Id)
        {
            if (sample.Vehicle is null || sample.Vehicle.Value.ValueKind == System.Text.Json.JsonValueKind.Null)
                return "Verbonden · wacht op voertuig";
            return sample.Paused ? "Verbonden · gepauzeerd" : "Verbonden · live rijdata";
        }

        if (directory is null) return "Spelmap niet gevonden";
        if (!installed) return "Spel gevonden · plugin ontbreekt";
        if (!game.IsRunning()) return "Plugin geïnstalleerd · spel gesloten";
        if (_snapshot is null) return "Spel draait · server gestopt";
        if (_snapshot.Simulated) return "Spel draait · server in demomodus";
        return "Spel draait · geen actieve telemetrie";
    }

    private void OpenDashboard() => ShowAction(() =>
    {
        if (_snapshot is null || _busy)
        {
            ShowWindow();
            ShowMessage(_busy ? "De server wordt gestopt." :
                _server.IsOwned ? "De server start nog. Open het dashboard zodra hij draait." :
                _server.ExitMessage ?? "Start eerst de server.");
            return;
        }
        Process.Start(new ProcessStartInfo(ServerProcess.DashboardUrl) { UseShellExecute = true })?.Dispose();
    });

    private void ShowAction(Action action)
    {
        try { action(); }
        catch (UnauthorizedAccessException)
        {
            ShowMessage("Windows weigert toegang tot deze map. Controleer de schrijfrechten van de Steam-installatie.");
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

    private async Task QuitAsync()
    {
        if (_busy || _exiting) return;
        _exiting = true;
        _timer.Stop();
        try { await _server.StopAsync(); }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or Win32Exception)
        {
            ShowMessage(ex.Message);
        }
        finally { ExitThread(); }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer.Dispose();
            _icon.Dispose();
            _menu.Dispose();
            _window.Dispose();
            _server.Dispose();
        }
        base.Dispose(disposing);
    }

    private sealed record GameRow(Label Status, Label Path, Button Install)
    {
        public string? Directory { get; set; }
    }
}
