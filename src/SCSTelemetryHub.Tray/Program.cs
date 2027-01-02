namespace SCSTelemetryHub.Tray;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args is ["--setup-plugin", var game])
            return SetupPlugins.Install(game);
        if (args is ["--remove-setup-plugins"])
            return SetupPlugins.Remove();
        if (args is ["--enable-startup"])
            return WindowsStartup.ConfigureFromSetup(true);
        if (args is ["--disable-startup"])
            return WindowsStartup.ConfigureFromSetup(false);

        bool startWithWindows = args is ["--start-with-windows"];
        bool resumeDemo = args is ["--resume-demo"];
        bool startHidden = startWithWindows || resumeDemo || args is ["--resume-tray"];
        UiLanguage.Initialize();
        using var instance = new Mutex(true, @"Local\SCSTelemetryHub.Tray", out bool firstInstance);
        ApplicationConfiguration.Initialize();
        Application.SetColorMode(SystemColorMode.System);
        if (!firstInstance)
        {
            if (!startHidden)
                MessageBox.Show(UiLanguage.T("AlreadyRunning"), "SCS Telemetry Hub");
            return 0;
        }

        using var app = new HubTray(startWithWindows || resumeDemo, startHidden, resumeDemo);
        Application.Run(app);
        return 0;
    }
}
