using System.Text.Json;
using System.Text.Json.Serialization;

namespace SCSTelemetryHub.Core;

public enum GameId
{
    Unknown = 0,
    EuroTruckSimulator2 = 1,
    AmericanTruckSimulator = 2
}

public sealed record TelemetrySnapshot(
    ulong Sequence,
    DateTimeOffset Timestamp,
    GameId Game,
    bool Connected,
    bool Paused)
{
    public bool Simulated { get; init; }
    public VehicleTelemetry? Vehicle { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? GameVersion { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public GameUnits? Units { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public JsonElement? Sdk { get; init; }

    public static TelemetrySnapshot Disconnected { get; } = new(
        Sequence: 0,
        Timestamp: DateTimeOffset.UnixEpoch,
        Game: GameId.Unknown,
        Connected: false,
        Paused: false);
}

public sealed record GameUnits(
    bool? Miles = null, bool? Gallons = null, bool? Fahrenheit = null, bool? Pounds = null);

public sealed record VehicleTelemetry(
    double? SpeedKph,
    int? EngineRpm,
    int? Gear,
    double? FuelPercent,
    double? Steering,
    double? Throttle,
    double? Brake,
    bool? LeftIndicator,
    bool? RightIndicator);
