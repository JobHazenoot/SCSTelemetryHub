namespace SCSTelemetryHub.Server;

internal sealed class TrayShutdownService(IHostApplicationLifetime lifetime) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Console.In.ReadLineAsync(stoppingToken);
        lifetime.StopApplication();
    }
}
