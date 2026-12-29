using System.IO.MemoryMappedFiles;
using System.Runtime.Versioning;
using System.Text.Json;
using SCSTelemetryHub.Core;
using SCSTelemetryHub.Protocol;

namespace SCSTelemetryHub.Server;

[SupportedOSPlatform("windows")]
internal sealed class LiveTelemetryService(TelemetrySnapshotStore store) : BackgroundService
{
    private readonly GameSessionInfo _gameSession = new();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(100));
        using var stopTimer = stoppingToken.Register(timer.Dispose);
        do
        {
            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() * 1_000;
            var ets2 = Read(TelemetryProtocol.Ets2MappingName, GameId.EuroTruckSimulator2, now);
            var ats = Read(TelemetryProtocol.AtsMappingName, GameId.AmericanTruckSimulator, now);
            var snapshot = SelectGame(ets2, ats);
            store.Publish(snapshot is null ? TelemetrySnapshot.Disconnected : _gameSession.Enrich(snapshot));
        }
        while (await timer.WaitForNextTickAsync());
    }

    private static TelemetrySnapshot? SelectGame(TelemetrySnapshot? ets2, TelemetrySnapshot? ats)
    {
        if (ets2 is null || ats is null)
            return ets2 ?? ats;

        if (ets2.Paused != ats.Paused)
            return ets2.Paused ? ats : ets2;

        return ets2.Timestamp >= ats.Timestamp ? ets2 : ats;
    }

    private static TelemetrySnapshot? Read(string name, GameId expectedGame, long now)
    {
        try
        {
            if (!Mutex.TryOpenExisting(name + ".lock", out var mutex))
                return null;

            using (mutex)
            using (var map = MemoryMappedFile.OpenExisting(name, MemoryMappedFileRights.Read))
            using (var view = map.CreateViewAccessor(0,
                TelemetryProtocol.HeaderSize + TelemetryProtocol.SnapshotSize, MemoryMappedFileAccess.Read))
            {
                if (!TryAcquire(mutex))
                    return null;

                TelemetryHeader header;
                NativeTelemetrySnapshot snapshot;
                byte[]? sdkJson;
                try
                {
                    view.Read(0, out header);
                    view.Read(TelemetryProtocol.HeaderSize, out snapshot);
                    sdkJson = ReadSdkJson(map, header);
                }
                finally
                {
                    mutex.ReleaseMutex();
                }

                if (header.Magic != TelemetryProtocol.Magic ||
                    header.ProtocolMajor != TelemetryProtocol.MajorVersion ||
                    header.HeaderSize != TelemetryProtocol.HeaderSize ||
                    header.SnapshotSize < TelemetryProtocol.SnapshotSize ||
                    !header.Capabilities.HasFlag(TelemetryCapabilities.Vehicle) ||
                    header.Sequence == 0 || snapshot.Game != (uint)expectedGame ||
                    header.TimestampUnixMicroseconds < now - 5_000_000 ||
                    header.TimestampUnixMicroseconds > now + 1_000_000)
                    return null;

                return new(
                    header.Sequence,
                    DateTimeOffset.FromUnixTimeMilliseconds(header.TimestampUnixMicroseconds / 1_000),
                    expectedGame,
                    Connected: true,
                    Paused: snapshot.Flags.HasFlag(SnapshotFlags.Paused))
                {
                    Vehicle = snapshot.Flags.HasFlag(SnapshotFlags.VehiclePresent) ? ToVehicle(snapshot) : null,
                    Sdk = ParseSdkJson(sdkJson)
                };
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            // The game can close or recreate the mapping between polling and opening it.
            return null;
        }
    }

    private static byte[]? ReadSdkJson(MemoryMappedFile map, TelemetryHeader header)
    {
        if (header.Magic != TelemetryProtocol.Magic ||
            header.ProtocolMajor != TelemetryProtocol.MajorVersion ||
            header.HeaderSize != TelemetryProtocol.HeaderSize ||
            header.SnapshotSize != TelemetryProtocol.SnapshotSize ||
            !header.Capabilities.HasFlag(TelemetryCapabilities.SdkOutput))
            return null;

        using var view = map.CreateViewAccessor(0, 0, MemoryMappedFileAccess.Read);
        if (view.Capacity < TelemetryProtocol.SdkJsonOffset)
            return null;

        uint count = view.ReadUInt32(TelemetryProtocol.SdkJsonSizeOffset);
        if (count == 0 || count > TelemetryProtocol.SdkJsonCapacity ||
            TelemetryProtocol.SdkJsonOffset + (long)count > view.Capacity)
            return null;

        var buffer = new byte[count];
        return view.ReadArray(TelemetryProtocol.SdkJsonOffset, buffer, 0, buffer.Length) == buffer.Length
            ? buffer : null;
    }

    private static JsonElement? ParseSdkJson(byte[]? buffer)
    {
        if (buffer is null)
            return null;

        try
        {
            using var document = JsonDocument.Parse(buffer);
            return document.RootElement.ValueKind == JsonValueKind.Object ? document.RootElement.Clone() : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static bool TryAcquire(Mutex mutex)
    {
        try
        {
            return mutex.WaitOne(TimeSpan.FromMilliseconds(5));
        }
        catch (AbandonedMutexException)
        {
            // Ownership is transferred to this thread, but the last write may be incomplete.
            mutex.ReleaseMutex();
            return false;
        }
    }

    private static VehicleTelemetry ToVehicle(NativeTelemetrySnapshot snapshot) => new(
        SpeedKph: Math.Round(Finite(snapshot.SpeedMetersPerSecond) * 3.6, 1),
        EngineRpm: (int)Math.Clamp(Math.Round(Finite(snapshot.EngineRpm)), 0, int.MaxValue),
        Gear: snapshot.Gear,
        FuelPercent: snapshot.FuelCapacityLiters > 0
            ? Math.Round(Math.Clamp(Finite(snapshot.FuelLiters) / snapshot.FuelCapacityLiters * 100, 0, 100), 2)
            : 0,
        Steering: Math.Clamp(-Finite(snapshot.Steering), -1, 1),
        Throttle: Math.Clamp(Finite(snapshot.Throttle), 0, 1),
        Brake: Math.Clamp(Finite(snapshot.Brake), 0, 1),
        LeftIndicator: snapshot.Flags.HasFlag(SnapshotFlags.LeftIndicator),
        RightIndicator: snapshot.Flags.HasFlag(SnapshotFlags.RightIndicator));

    private static double Finite(float value) => float.IsFinite(value) ? value : 0;
}
