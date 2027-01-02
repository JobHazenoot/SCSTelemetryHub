using static SCSTelemetryHub.Tray.UiLanguage;

namespace SCSTelemetryHub.Tray;

internal sealed partial class HubTray
{
    private readonly ToolTip _toolTip = new();
    private Bitmap? _headerImage;
    private Font? _titleFont;
    private Font? _headingFont;

    private void BuildWindow()
    {
        _titleFont = new Font(_window.Font.FontFamily, 21, FontStyle.Bold);
        _headingFont = new Font(_window.Font.FontFamily, 11, FontStyle.Bold);
        _window.BackColor = SystemColors.Control;
        var viewport = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        var layout = Stack();
        layout.Dock = DockStyle.Top;
        layout.Padding = new Padding(22, 16, 22, 16);
        viewport.Controls.Add(layout);
        _window.Controls.Add(viewport);

        _headerImage = _appIcon.ToBitmap();
        var header = WithIcon(new PictureBox
        {
            Image = _headerImage, Size = new Size(42, 42), SizeMode = PictureBoxSizeMode.Zoom,
            Margin = new Padding(0, 0, 12, 0), Anchor = AnchorStyles.Left
        }, new Label
        {
            AutoSize = true, Text = "SCS Telemetry Hub", Font = _titleFont, Anchor = AnchorStyles.Left
        });
        header.Margin = new Padding(0, 0, 0, 16);
        layout.Controls.Add(header);

        var serverCard = Card();
        serverCard.Controls.Add(Heading(T("DashboardServer")));
        serverCard.Controls.Add(_serverStatus);
        serverCard.Controls.Add(new Label { AutoSize = true, Text = ServerProcess.DashboardUrl });
        _start.Click += (_, _) => StartServer();
        _stop.Click += async (_, _) => await StopServerAsync();
        var open = ActionButton(T("OpenDashboard"));
        open.Click += (_, _) => OpenDashboard();
        var copy = ActionButton(T("CopyUrl"));
        copy.Click += (_, _) => ShowAction(() => Clipboard.SetText(ServerProcess.DashboardUrl));
        serverCard.Controls.Add(ButtonRow(_start, _stop));
        serverCard.Controls.Add(ButtonRow(open, copy));
        layout.Controls.Add(serverCard);

        var gamesHeading = Heading(T("Games"));
        gamesHeading.Margin = new Padding(0, 4, 0, 8);
        layout.Controls.Add(gamesHeading);
        foreach (var game in Game.All)
        {
            var title = Heading(game.Name);
            var status = new Label { AutoSize = true };
            var path = new Label { AutoEllipsis = true, Dock = DockStyle.Fill, Height = 20 };
            var icon = new PictureBox
            {
                Size = new Size(40, 40), SizeMode = PictureBoxSizeMode.Zoom,
                Margin = new Padding(0, 2, 12, 0), Anchor = AnchorStyles.Top | AnchorStyles.Left
            };
            var launch = ActionButton(T("LaunchGame", game.ShortName));
            launch.Click += (_, _) => LaunchGame(game);
            var menuLaunch = new ToolStripMenuItem(T("LaunchGame", game.Name));
            menuLaunch.Click += (_, _) => LaunchGame(game);
            var install = ActionButton(T("InstallPlugin"));
            install.Click += (_, _) => InstallPlugin(game);
            var browse = ActionButton(T("Browse"));
            browse.Click += (_, _) => ChooseDirectory(game);
            _games.Add(game.Id, new GameRow(status, path, install, launch, menuLaunch, icon));

            var content = Stack();
            content.Controls.Add(title);
            content.Controls.Add(status);
            content.Controls.Add(path);
            content.Controls.Add(ButtonRow(launch, install, browse));
            var card = Card();
            card.Controls.Add(WithIcon(icon, content));
            layout.Controls.Add(card);
        }

        var settings = Card();
        settings.Controls.Add(Heading(T("Settings")));
        settings.Controls.Add(_demo);
        _startup.Click += (_, _) => ShowAction(() =>
        {
            bool enabled = !_startup.Checked;
            WindowsStartup.SetEnabled(enabled);
            _startup.Checked = enabled;
        });
        settings.Controls.Add(_startup);
        string helpPrefix = T("Help") + " · ";
        string releases = T("GitHubReleases");
        var help = new LinkLabel
        {
            AutoSize = true, Text = helpPrefix + releases,
            LinkArea = new LinkArea(helpPrefix.Length, releases.Length),
            Margin = new Padding(3, 10, 3, 3)
        };
        help.LinkClicked += (_, _) => OpenHelpLink(ReleaseUpdates.ReleasesPage);
        settings.Controls.Add(help);
        layout.Controls.Add(settings);

        var diagnostics = Card();
        diagnostics.Controls.Add(Heading(T("Diagnostics")));
        _diagnostics.Click += (_, _) => ShowAction(() =>
        {
            DiagnosticsSettings.SetEnabled(!_diagnostics.Checked);
            _diagnostics.Checked = DiagnosticsSettings.Enabled;
        });
        diagnostics.Controls.Add(_diagnostics);
        var openLogs = ActionButton(T("OpenDiagnosticsFolder"));
        openLogs.Click += (_, _) => OpenDiagnosticsFolder();
        diagnostics.Controls.Add(openLogs);
        diagnostics.Controls.Add(new Label { AutoSize = true, Text = string.Format(T("BuiltForApi"), "1.17", "1.01", "v1") });
        layout.Controls.Add(diagnostics);

        _window.FormClosing += (_, e) =>
        {
            if (e.CloseReason != CloseReason.UserClosing || _exiting) return;
            e.Cancel = true;
            _window.Hide();
        };
    }

    private Label Heading(string text) => new() { AutoSize = true, Font = _headingFont, Text = text };

    private static Button ActionButton(string text) => new()
    {
        AutoSize = true, Text = text, FlatStyle = FlatStyle.System,
        MinimumSize = new Size(0, 30), Padding = new Padding(8, 0, 8, 0)
    };

    private static TableLayoutPanel Stack()
    {
        var layout = new TableLayoutPanel
        {
            AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Dock = DockStyle.Fill,
            ColumnCount = 1, Margin = Padding.Empty
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        return layout;
    }

    private static TableLayoutPanel Card()
    {
        var card = Stack();
        card.BackColor = SystemColors.Window;
        card.Padding = new Padding(12, 10, 12, 10);
        card.Margin = new Padding(0, 0, 0, 10);
        return card;
    }

    private static TableLayoutPanel WithIcon(PictureBox icon, Control content)
    {
        var layout = Stack();
        layout.ColumnCount = 2;
        layout.ColumnStyles.Clear();
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.Controls.Add(icon, 0, 0);
        layout.Controls.Add(content, 1, 0);
        return layout;
    }

    private static FlowLayoutPanel ButtonRow(params Control[] controls)
    {
        var row = new FlowLayoutPanel
        {
            AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Dock = DockStyle.Fill,
            Margin = new Padding(0, 4, 0, 0), WrapContents = false
        };
        row.Controls.AddRange(controls);
        return row;
    }
}
