using System.Diagnostics;
using System.Text.Json;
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
                Vehicle = vehicle,
                Sdk = JsonSerializer.SerializeToElement(new
                {
                    channels = new Dictionary<string, object>
                    {
                        ["truck.navigation.distance"] = 162_000 - phase * 50,
                        ["truck.navigation.time"] = 7_560 - phase * 2,
                        ["truck.navigation.speed.limit"] = 80 / 3.6,
                        ["truck.cruise_control"] = phase is >= 15 and < 25 ? 75 / 3.6 : 0,
                        ["truck.fuel.range"] = 780 - phase * .3,
                        ["truck.light.beam.low"] = true,
                        ["truck.light.beam.high"] = phase is >= 9 and < 14,
                        ["truck.brake.parking"] = speed == 0,
                        ["truck.brake.motor"] = phase is >= 25 and < 30,
                        ["truck.brake.retarder"] = phase is >= 30 and < 37 ? 2 : 0,
                        ["truck.hazard.warning"] = false,
                        ["truck.light.beacon"] = phase is >= 3 and < 9,
                        ["truck.differential_lock"] = phase is >= 0 and < 3,
                        ["truck.brake.air.pressure.warning"] = false,
                        ["truck.wipers"] = phase is >= 36 and < 44,
                        ["game.time"] = 892 + (int)(phase / 3),
                        ["rest.stop"] = 260,
                        ["job.cargo.damage"] = 0
                    },
                    configurations = new
                    {
                        truck = new Dictionary<string, object> { ["rpm.limit"] = 2_500 },
                        job = new Dictionary<string, object>
                        {
                            ["source.city"] = "Rotterdam",
                            ["destination.city"] = "Duisburg",
                            ["cargo"] = "Steel coils",
                            ["cargo.id"] = "steel_coils",
                            ["cargo.mass"] = 18_000,
                            ["income"] = 7_850,
                            ["delivery.time"] = 1_075,
                            ["planned_distance.km"] = 217
                        }
                    }
                })
            });
        }
        while (await timer.WaitForNextTickAsync());
    }
}
