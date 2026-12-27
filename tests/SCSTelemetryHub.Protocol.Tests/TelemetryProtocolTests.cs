using System.Runtime.InteropServices;
using SCSTelemetryHub.Protocol;

namespace SCSTelemetryHub.Protocol.Tests;

public sealed class TelemetryProtocolTests
{
    [Fact]
    public void HeaderHasStableInitialSize()
    {
        Assert.Equal(TelemetryProtocol.HeaderSize, Marshal.SizeOf<TelemetryHeader>());
    }

    [Fact]
    public void NativeSnapshotMatchesCppLayout()
    {
        Assert.Equal(TelemetryProtocol.SnapshotSize, Marshal.SizeOf<NativeTelemetrySnapshot>());
        Assert.Equal(8, Marshal.OffsetOf<NativeTelemetrySnapshot>(nameof(NativeTelemetrySnapshot.SpeedMetersPerSecond)).ToInt32());
        Assert.Equal(36, Marshal.OffsetOf<NativeTelemetrySnapshot>(nameof(NativeTelemetrySnapshot.Brake)).ToInt32());
    }

    [Fact]
    public void MappingNameIsVersioned()
    {
        Assert.EndsWith(".v1", TelemetryProtocol.WindowsMappingName, StringComparison.Ordinal);
    }
}
