using SCSTelemetryHub.Core;

namespace SCSTelemetryHub.Core.Tests;

public sealed class TelemetrySnapshotStoreTests
{
    [Fact]
    public void StartsDisconnected()
    {
        var store = new TelemetrySnapshotStore();

        Assert.False(store.Current.Connected);
        Assert.Equal(GameId.Unknown, store.Current.Game);
    }

    [Fact]
    public void PublishReplacesCurrentSnapshot()
    {
        var store = new TelemetrySnapshotStore();
        var snapshot = new TelemetrySnapshot(
            Sequence: 42,
            Timestamp: DateTimeOffset.UtcNow,
            Game: GameId.EuroTruckSimulator2,
            Connected: true,
            Paused: false);

        store.Publish(snapshot);

        Assert.Same(snapshot, store.Current);
    }
}
