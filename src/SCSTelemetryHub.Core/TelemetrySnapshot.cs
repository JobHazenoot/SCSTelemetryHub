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
    public static TelemetrySnapshot Disconnected { get; } = new(
        Sequence: 0,
        Timestamp: DateTimeOffset.UnixEpoch,
        Game: GameId.Unknown,
        Connected: false,
        Paused: false);
}
