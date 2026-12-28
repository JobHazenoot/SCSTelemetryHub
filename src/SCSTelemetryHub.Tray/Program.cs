namespace SCSTelemetryHub.Tray;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args is ["--setup-plugins", var report, var language])
            return SetupPlugins.Install(report, language);
        if (args is ["--remove-setup-plugins"])
            return SetupPlugins.Remove();
        if (args is ["--enable-startup"])
            return WindowsStartup.ConfigureFromSetup(true);
        if (args is ["--disable-startup"])
            return WindowsStartup.ConfigureFromSetup(false);

        bool startWithWindows = args is ["--start-with-windows"];
        UiLanguage.Initialize();
        using var instance = new Mutex(true, @"Local\SCSTelemetryHub.Tray", out bool firstInstance);
        ApplicationConfiguration.Initialize();
        if (!firstInstance)
        {
            if (!startWithWindows)
                MessageBox.Show(UiLanguage.T("AlreadyRunning"), "SCS Telemetry Hub");
            return 0;
        }

        using var app = new HubTray(startWithWindows);
        Application.Run(app);
        return 0;
    }
}
