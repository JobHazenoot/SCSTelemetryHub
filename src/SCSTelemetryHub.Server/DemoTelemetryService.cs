using System.Diagnostics;
using System.Text.Json;
using SCSTelemetryHub.Core;

namespace SCSTelemetryHub.Server;

internal sealed class DemoTelemetryService(TelemetrySnapshotStore store) : BackgroundService
{
    private static readonly object[] RecentEvents =
    [
        new { sequence = 1, id = "job.delivered", attributes = new Dictionary<string, object>
        {
            ["revenue"] = 6_450, ["earned.xp"] = 285, ["distance.km"] = 184.5
        } },
        new { sequence = 2, id = "player.tollgate.paid", attributes = new Dictionary<string, object>
        {
            ["pay.amount"] = 22
        } }
    ];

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
            int engineRpm = gear == 0 ? 650 : 850 + (int)((speed - (gear - 1) * 10) * 75);
            double fuelPercent = Math.Round(75 - phase / 20, 2);
            double brake = phase >= 25 && phase < 37 ? 0.4 : 0;

            var vehicle = new VehicleTelemetry(
                SpeedKph: Math.Round(speed, 1),
                EngineRpm: engineRpm,
                Gear: gear,
                FuelPercent: fuelPercent,
                Steering: Math.Round(steering, 2),
                Throttle: phase < 15 ? 0.65 : phase < 25 ? 0.22 : 0,
                Brake: brake,
                LeftIndicator: blinkOn && phase >= 3 && phase < 9,
                RightIndicator: blinkOn && phase >= 28 && phase < 34);

            store.Publish(new TelemetrySnapshot(
                ++sequence, DateTimeOffset.UtcNow, GameId.EuroTruckSimulator2, Connected: true, Paused: false)
            {
                Simulated = true,
                Vehicle = vehicle,
                Sdk = JsonSerializer.SerializeToElement(new
                {
                    eventSequence = RecentEvents.Length,
                    events = RecentEvents,
                    channels = new Dictionary<string, object>
                    {
                        ["truck.navigation.distance"] = 162_000 - phase * 50,
                        ["truck.navigation.time"] = 7_560 - phase * 2,
                        ["truck.navigation.speed.limit"] = 80 / 3.6,
                        ["truck.cruise_control"] = phase is >= 15 and < 25 ? 75 / 3.6 : 0,
                        ["truck.input.clutch"] = phase < 3 ? (3 - phase) / 3 : 0,
                        ["truck.odometer"] = 83_246 + elapsed * .014,
                        ["truck.fuel.amount"] = fuelPercent * 6,
                        ["truck.fuel.range"] = 780 - phase * .3,
                        ["truck.fuel.consumption.average"] = .29,
                        ["truck.fuel.warning"] = false,
                        ["truck.adblue"] = 35 - phase / 100,
                        ["truck.adblue.warning"] = false,
                        ["truck.brake.air.pressure"] = 118 - brake * 7,
                        ["truck.oil.pressure"] = 27 + engineRpm * .02,
                        ["truck.oil.temperature"] = 88 + phase / 15,
                        ["truck.water.temperature"] = 84 + phase / 15,
                        ["truck.brake.temperature"] = 46 + brake * 25,
                        ["truck.battery.voltage"] = 27.4,
                        ["truck.dashboard.backlight"] = .65,
                        ["truck.oil.pressure.warning"] = false,
                        ["truck.water.temperature.warning"] = false,
                        ["truck.battery.voltage.warning"] = false,
                        ["truck.engine.enabled"] = true,
                        ["truck.electric.enabled"] = true,
                        ["truck.wear.engine"] = .03,
                        ["truck.wear.transmission"] = .02,
                        ["truck.wear.cabin"] = .01,
                        ["truck.wear.chassis"] = .04,
                        ["truck.wear.wheels"] = .12,
                        ["truck.wheel.on_ground"] = new Dictionary<int, bool> { [0] = true, [1] = true, [2] = true, [3] = true, [4] = true, [5] = true },
                        ["truck.lift_axle.indicator"] = false,
                        ["truck.trailer.lift_axle.indicator"] = false,
                        ["trailer.0.connected"] = true,
                        ["trailer.0.wear.body"] = .025,
                        ["trailer.0.wear.chassis"] = .035,
                        ["trailer.0.wear.wheels"] = .085,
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
                        ["job.cargo.damage"] = .024
                    },
                    configurations = new
                    {
                        truck = new Dictionary<string, object>
                        {
                            ["brand"] = "Demo Motors",
                            ["name"] = "T-480",
                            ["license.plate"] = "DEMO 480",
                            ["license.plate.country"] = "NL",
                            ["gears.forward"] = 12,
                            ["gears.reverse"] = 2,
                            ["rpm.limit"] = 2_500,
                            ["retarder.steps"] = 5,
                            ["fuel.capacity"] = 600,
                            ["wheels.count"] = 6,
                            ["adblue.capacity"] = 50
                        },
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
