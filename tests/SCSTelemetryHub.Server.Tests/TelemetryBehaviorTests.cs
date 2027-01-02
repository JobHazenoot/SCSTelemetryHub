using System.Net;
using System.Runtime.Versioning;
using System.Text.Json;
using SCSTelemetryHub.Core;
using SCSTelemetryHub.Protocol;

namespace SCSTelemetryHub.Server.Tests;

public sealed class TelemetryBehaviorTests
{
    [Fact]
    [SupportedOSPlatform("windows")]
    public void KeepsTheCurrentGameUntilItPausesOrDisappears()
    {
        var ets = new TelemetrySnapshot(1, DateTimeOffset.UnixEpoch, GameId.EuroTruckSimulator2, true, false);
        var ats = ets with { Timestamp = ets.Timestamp.AddMilliseconds(10), Game = GameId.AmericanTruckSimulator };

        Assert.Same(ats, LiveTelemetryService.SelectGame(ets, ats, GameId.Unknown));
        Assert.Same(ets, LiveTelemetryService.SelectGame(ets, ats, ets.Game));
        Assert.Same(ats, LiveTelemetryService.SelectGame(ets with { Paused = true }, ats, ets.Game));
        Assert.Same(ats, LiveTelemetryService.SelectGame(null, ats, ets.Game));
        Assert.Equal(ets.Game, LiveTelemetryService.SelectGame(ets with { Paused = true }, ats with { Paused = true }, ets.Game)?.Game);
    }

    [Fact]
    public void ReusesOnePayloadPerSnapshot()
    {
        var store = new TelemetrySnapshotStore();
        var frames = new TelemetryFrames(store);
        var initial = frames.Current();
        Assert.Equal(initial, frames.Current());

        store.Publish(TelemetrySnapshot.Disconnected with { Sequence = 1 });
        var second = frames.Current();
        Assert.NotEqual(initial, second);
        Assert.Equal(second, frames.Current());
    }

    [Fact]
    [SupportedOSPlatform("windows")]
    public void SeparatesUnavailableFieldsFromReportedZeroAndFalse()
    {
        var native = new NativeTelemetrySnapshot { FuelCapacityLiters = 600 };
        var unknown = LiveTelemetryService.ToVehicle(native, hasAvailability: true, sdk: null);
        Assert.Equal(new VehicleTelemetry(null, null, null, null, null, null, null, null, null), unknown);

        native.Flags = SnapshotFlags.SpeedKnown | SnapshotFlags.RpmKnown | SnapshotFlags.GearKnown
            | SnapshotFlags.FuelKnown | SnapshotFlags.SteeringKnown | SnapshotFlags.ThrottleKnown
            | SnapshotFlags.BrakeKnown | SnapshotFlags.LeftIndicatorKnown | SnapshotFlags.RightIndicatorKnown;
        var zero = LiveTelemetryService.ToVehicle(native, hasAvailability: true, sdk: null);
        Assert.Equal(new VehicleTelemetry(0, 0, 0, 0, 0, 0, 0, false, false), zero);

        native.SpeedMetersPerSecond = float.NaN;
        native.FuelCapacityLiters = 0;
        var invalid = LiveTelemetryService.ToVehicle(native, hasAvailability: true, sdk: null);
        Assert.Null(invalid.SpeedKph);
        Assert.Null(invalid.FuelPercent);
    }

    [Fact]
    [SupportedOSPlatform("windows")]
    public void UsesLegacySdkChannelsToConfirmZeroAndFalse()
    {
        var native = new NativeTelemetrySnapshot { Gear = 4, Flags = SnapshotFlags.RightIndicator };
        using var sdk = JsonDocument.Parse("""{"channels":{"truck.speed":0,"truck.light.lblinker":false,"truck.input.throttle":null}}""");
        var fallback = LiveTelemetryService.ToVehicle(native, hasAvailability: false, sdk.RootElement);
        Assert.Equal(new VehicleTelemetry(0, null, 4, null, null, null, null, false, true), fallback);

        var binaryOnly = LiveTelemetryService.ToVehicle(native, hasAvailability: false, sdk: null);
        Assert.Null(binaryOnly.SpeedKph);
        Assert.Null(binaryOnly.LeftIndicator);
        Assert.True(binaryOnly.RightIndicator);
        Assert.Equal(4, binaryOnly.Gear);
    }

    [Fact]
    public void WildcardPrefersInterfacesWithAGateway()
    {
        var ethernet = new DashboardNetwork.Candidate(IPAddress.Parse("192.168.1.7"), HasGateway: true);
        var virtualNic = new DashboardNetwork.Candidate(IPAddress.Parse("192.168.44.1"), HasGateway: false);
        Uri[] wildcard = [new("http://0.0.0.0:5180")];

        Assert.Equal([ethernet.Address], DashboardNetwork.SelectAddresses(wildcard, [virtualNic, ethernet, ethernet]));
        Assert.Equal([virtualNic.Address], DashboardNetwork.SelectAddresses(wildcard, [virtualNic]));
        Assert.Equal([virtualNic.Address],
            DashboardNetwork.SelectAddresses([new("http://192.168.44.1:5180")], [virtualNic, ethernet]));
        Assert.Empty(DashboardNetwork.SelectAddresses([new("http://127.0.0.1:5180")], [virtualNic, ethernet]));
    }
}
