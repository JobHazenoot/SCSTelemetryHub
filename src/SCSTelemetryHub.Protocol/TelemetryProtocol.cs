using System.Runtime.InteropServices;

namespace SCSTelemetryHub.Protocol;

public static class TelemetryProtocol
{
    public const uint Magic = 0x53435448; // "SCTH"
    public const ushort MajorVersion = 1;
    public const ushort MinorVersion = 2;
    public const string WindowsMappingName = @"Local\SCSTelemetryHub.v1";
    public const string Ets2MappingName = WindowsMappingName + ".ets2";
    public const string AtsMappingName = WindowsMappingName + ".ats";
    public const int HeaderSize = 40;
    public const int SnapshotSize = 40;
    public const int SdkJsonSizeOffset = HeaderSize + SnapshotSize;
    public const int SdkJsonOffset = SdkJsonSizeOffset + sizeof(uint);
    public const int SdkJsonCapacity = 4 * 1024 * 1024;
}

[Flags]
public enum TelemetryCapabilities : ulong
{
    None = 0,
    Vehicle = 1UL << 0,
    Trailers = 1UL << 1,
    Wheels = 1UL << 2,
    Navigation = 1UL << 3,
    Job = 1UL << 4,
    GameplayEvents = 1UL << 5,
    InputDevices = 1UL << 6,
    SdkOutput = 1UL << 7,
    VehicleFieldAvailability = 1UL << 8
}

[StructLayout(LayoutKind.Sequential, Pack = 8)]
public struct TelemetryHeader
{
    public uint Magic;
    public ushort ProtocolMajor;
    public ushort ProtocolMinor;
    public uint HeaderSize;
    public uint SnapshotSize;
    public ulong Sequence;
    public long TimestampUnixMicroseconds;
    public TelemetryCapabilities Capabilities;
}

[Flags]
public enum SnapshotFlags : uint
{
    Paused = 1U << 0,
    VehiclePresent = 1U << 1,
    LeftIndicator = 1U << 2,
    RightIndicator = 1U << 3,
    SpeedKnown = 1U << 4,
    RpmKnown = 1U << 5,
    GearKnown = 1U << 6,
    FuelKnown = 1U << 7,
    SteeringKnown = 1U << 8,
    ThrottleKnown = 1U << 9,
    BrakeKnown = 1U << 10,
    LeftIndicatorKnown = 1U << 11,
    RightIndicatorKnown = 1U << 12
}

[StructLayout(LayoutKind.Sequential, Pack = 8)]
public struct NativeTelemetrySnapshot
{
    public uint Game;
    public SnapshotFlags Flags;
    public float SpeedMetersPerSecond;
    public float EngineRpm;
    public int Gear;
    public float FuelLiters;
    public float FuelCapacityLiters;
    public float Steering;
    public float Throttle;
    public float Brake;
}
