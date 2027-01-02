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
            var previous = store.Current;
            var snapshot = SelectGame(ets2, ats, previous.Game);
            var next = snapshot is null ? TelemetrySnapshot.Disconnected : _gameSession.Enrich(snapshot);
            if (next.Game != previous.Game || next.Sequence != previous.Sequence || next.Timestamp != previous.Timestamp ||
                next.GameVersion != previous.GameVersion || next.Units != previous.Units)
                store.Publish(next);
        }
        while (await timer.WaitForNextTickAsync());
    }

    internal static TelemetrySnapshot? SelectGame(TelemetrySnapshot? ets2, TelemetrySnapshot? ats, GameId current)
    {
        if (ets2 is null || ats is null)
            return ets2 ?? ats;

        if (ets2.Paused != ats.Paused)
            return ets2.Paused ? ats : ets2;

        return current switch
        {
            GameId.EuroTruckSimulator2 => ets2,
            GameId.AmericanTruckSimulator => ats,
            _ => ets2.Timestamp >= ats.Timestamp ? ets2 : ats
        };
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

                var sdk = ParseSdkJson(sdkJson);
                return new(
                    header.Sequence,
                    DateTimeOffset.FromUnixTimeMilliseconds(header.TimestampUnixMicroseconds / 1_000),
                    expectedGame,
                    Connected: true,
                    Paused: snapshot.Flags.HasFlag(SnapshotFlags.Paused))
                {
                    Vehicle = snapshot.Flags.HasFlag(SnapshotFlags.VehiclePresent)
                        ? ToVehicle(snapshot, header.Capabilities.HasFlag(TelemetryCapabilities.VehicleFieldAvailability), sdk)
                        : null,
                    Sdk = sdk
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

    internal static VehicleTelemetry ToVehicle(NativeTelemetrySnapshot snapshot, bool hasAvailability, JsonElement? sdk)
    {
        JsonElement channels = default;
        if (!hasAvailability && sdk is { ValueKind: JsonValueKind.Object } && sdk.Value.TryGetProperty("channels", out var value)
            && value.ValueKind == JsonValueKind.Object)
            channels = value;

        JsonValueKind LegacyKind(string name) =>
            channels.ValueKind == JsonValueKind.Object && channels.TryGetProperty(name, out var channel)
                ? channel.ValueKind
                : JsonValueKind.Undefined;

        // Old plugins wrote zero for missing fields. A reported SDK value can confirm a real zero or false.
        bool KnownNumber(double number, SnapshotFlags flag, string name) =>
            double.IsFinite(number) && (hasAvailability
                ? snapshot.Flags.HasFlag(flag)
                : number != 0 || LegacyKind(name) == JsonValueKind.Number);

        bool? Indicator(SnapshotFlags state, SnapshotFlags known, string name)
        {
            bool on = snapshot.Flags.HasFlag(state);
            return (hasAvailability ? snapshot.Flags.HasFlag(known)
                : on || LegacyKind(name) is JsonValueKind.True or JsonValueKind.False) ? on : null;
        }

        return new(
            SpeedKph: KnownNumber(snapshot.SpeedMetersPerSecond, SnapshotFlags.SpeedKnown, "truck.speed")
                ? Math.Round(snapshot.SpeedMetersPerSecond * 3.6, 1) : null,
            EngineRpm: KnownNumber(snapshot.EngineRpm, SnapshotFlags.RpmKnown, "truck.engine.rpm")
                ? (int)Math.Clamp(Math.Round(snapshot.EngineRpm), 0, int.MaxValue) : null,
            Gear: KnownNumber(snapshot.Gear, SnapshotFlags.GearKnown, "truck.engine.gear") ? snapshot.Gear : null,
            FuelPercent: KnownNumber(snapshot.FuelLiters, SnapshotFlags.FuelKnown, "truck.fuel.amount")
                && float.IsFinite(snapshot.FuelCapacityLiters) && snapshot.FuelCapacityLiters > 0
                ? Math.Round(Math.Clamp((double)snapshot.FuelLiters / snapshot.FuelCapacityLiters * 100, 0, 100), 2) : null,
            Steering: KnownNumber(snapshot.Steering, SnapshotFlags.SteeringKnown, "truck.input.steering")
                ? Math.Clamp(-(double)snapshot.Steering, -1, 1) : null,
            Throttle: KnownNumber(snapshot.Throttle, SnapshotFlags.ThrottleKnown, "truck.input.throttle")
                ? Math.Clamp(snapshot.Throttle, 0, 1) : null,
            Brake: KnownNumber(snapshot.Brake, SnapshotFlags.BrakeKnown, "truck.input.brake")
                ? Math.Clamp(snapshot.Brake, 0, 1) : null,
            LeftIndicator: Indicator(SnapshotFlags.LeftIndicator, SnapshotFlags.LeftIndicatorKnown, "truck.light.lblinker"),
            RightIndicator: Indicator(SnapshotFlags.RightIndicator, SnapshotFlags.RightIndicatorKnown, "truck.light.rblinker"));
    }
}
