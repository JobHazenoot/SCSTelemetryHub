using System.Diagnostics;
using SCSTelemetryHub.Core;

namespace SCSTelemetryHub.Server;

internal sealed class DemoTelemetryService(TelemetrySnapshotStore store) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var clock = Stopwatch.StartNew();
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(100));
        using var stopTimer = stoppingToken.Register(timer.Dispose);
        ulong sequence = 0;

        do
        {
            double elapsed = clock.Elapsed.TotalSeconds;
            double phase = elapsed % 40;
            double speed = phase switch
            {
                < 15 => phase * 5,
                < 25 => 75,
                < 37 => (37 - phase) * 6.25,
                _ => 0
            };
            int gear = speed > 0 ? Math.Min(8, 1 + (int)(speed / 10)) : 0;
            double steering = phase switch
            {
                >= 4 and < 9 => -0.5 * Math.Sin(Math.PI * (phase - 4) / 5),
                >= 29 and < 34 => 0.5 * Math.Sin(Math.PI * (phase - 29) / 5),
                _ => 0
            };
            bool blinkOn = phase % 1 < 0.5;

            var vehicle = new VehicleTelemetry(
                SpeedKph: Math.Round(speed, 1),
                EngineRpm: gear == 0 ? 650 : 850 + (int)((speed - (gear - 1) * 10) * 75),
                Gear: gear,
                FuelPercent: Math.Round(75 - phase / 20, 2),
                Steering: Math.Round(steering, 2),
                Throttle: phase < 15 ? 0.65 : phase < 25 ? 0.22 : 0,
                Brake: phase >= 25 && phase < 37 ? 0.4 : 0,
                LeftIndicator: blinkOn && phase >= 3 && phase < 9,
                RightIndicator: blinkOn && phase >= 28 && phase < 34);

            store.Publish(new TelemetrySnapshot(
                ++sequence, DateTimeOffset.UtcNow, GameId.EuroTruckSimulator2, Connected: true, Paused: false)
            {
                Simulated = true,
                Vehicle = vehicle
            });
        }
        while (await timer.WaitForNextTickAsync());
    }
}
