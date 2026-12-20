using System.Runtime.InteropServices;
using SCSTelemetryHub.Protocol;

namespace SCSTelemetryHub.Protocol.Tests;

public sealed class TelemetryProtocolTests
{
    [Fact]
    public void HeaderHasStableInitialSize()
    {
        Assert.Equal(40, Marshal.SizeOf<TelemetryHeader>());
    }

    [Fact]
    public void MappingNameIsVersioned()
    {
        Assert.EndsWith(".v1", TelemetryProtocol.WindowsMappingName, StringComparison.Ordinal);
    }
}
