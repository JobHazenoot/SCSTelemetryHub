namespace SCSTelemetryHub.Tray;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        UiLanguage.Initialize();
        using var instance = new Mutex(true, @"Local\SCSTelemetryHub.Tray", out bool firstInstance);
        ApplicationConfiguration.Initialize();
        if (!firstInstance)
        {
            MessageBox.Show(UiLanguage.T("AlreadyRunning"), "SCS Telemetry Hub");
            return;
        }

        using var app = new HubTray();
        Application.Run(app);
    }
}
