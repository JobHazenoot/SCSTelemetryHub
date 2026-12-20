using System.Runtime.InteropServices;

namespace SCSTelemetryHub.Protocol;

public static class TelemetryProtocol
{
    public const uint Magic = 0x53435448; // "SCTH"
    public const ushort MajorVersion = 1;
    public const ushort MinorVersion = 0;
    public const string WindowsMappingName = @"Local\SCSTelemetryHub.v1";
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
    InputDevices = 1UL << 6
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
