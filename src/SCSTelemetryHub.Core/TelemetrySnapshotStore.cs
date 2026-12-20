namespace SCSTelemetryHub.Core;

public sealed class TelemetrySnapshotStore
{
    private TelemetrySnapshot _current = TelemetrySnapshot.Disconnected;

    public TelemetrySnapshot Current => Volatile.Read(ref _current);

    public void Publish(TelemetrySnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        Volatile.Write(ref _current, snapshot);
    }
}
