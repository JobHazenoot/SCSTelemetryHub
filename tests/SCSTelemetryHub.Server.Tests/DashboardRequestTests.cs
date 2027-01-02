using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;

namespace SCSTelemetryHub.Server.Tests;

public sealed class DashboardRequestTests
{
    [Theory]
    [InlineData("127.0.0.1:5180", "127.0.0.1", "127.0.0.1", true)]
    [InlineData("localhost:5180", "127.0.0.1", "127.0.0.1", true)]
    [InlineData("[::1]:5180", "::1", "::1", true)]
    [InlineData("192.168.1.7:5180", "192.168.1.7", "192.168.1.20", true)]
    [InlineData("192.168.1.7:5180", "::ffff:192.168.1.7", "::ffff:192.168.1.20", true)]
    [InlineData("unlisted.example:5180", "127.0.0.1", "127.0.0.1", false)]
    [InlineData("localhost:5180", "192.168.1.7", "192.168.1.20", false)]
    [InlineData("192.168.1.6:5180", "192.168.1.7", "192.168.1.20", false)]
    [InlineData("192.168.1.7:5181", "192.168.1.7", "192.168.1.20", false)]
    [InlineData("192.168.1.7", "192.168.1.7", "192.168.1.20", false)]
    public void HostMustMatchTheListener(string host, string local, string remote, bool allowed)
    {
        var context = new DefaultHttpContext();
        context.Request.Host = new HostString(host);
        context.Request.Scheme = "http";
        context.Connection.LocalPort = 5180;
        context.Connection.LocalIpAddress = IPAddress.Parse(local);
        context.Connection.RemoteIpAddress = IPAddress.Parse(remote);

        Assert.Equal(allowed, DashboardRequest.HasLocalHost(context));
    }

    [Theory]
    [InlineData("http", "192.168.1.7:5180", "http://192.168.1.7:5180", true)]
    [InlineData("http", "[::1]:5180", "http://[::1]:5180", true)]
    [InlineData("https", "192.168.1.7:443", "https://192.168.1.7", true)]
    [InlineData("http", "localhost:5180", "http://127.0.0.1:5180", false)]
    [InlineData("http", "localhost:5180", "http://localhost:5181", false)]
    [InlineData("https", "192.168.1.7:5180", "http://192.168.1.7:5180", false)]
    [InlineData("http", "192.168.1.7:5180", "null", false)]
    [InlineData("http", "192.168.1.7:5180", "", false)]
    [InlineData("http", "192.168.1.7:5180", null, true)]
    public void OriginMustMatchTheDashboard(string scheme, string host, string? origin, bool allowed)
    {
        var request = new DefaultHttpContext().Request;
        request.Scheme = scheme;
        request.Host = new HostString(host);
        if (origin is not null) request.Headers["Origin"] = origin;

        Assert.Equal(allowed, DashboardRequest.HasSameOrigin(request));
    }

    [Fact]
    public void RejectsMultipleOriginValues()
    {
        var request = new DefaultHttpContext().Request;
        request.Scheme = "http";
        request.Host = new HostString("localhost:5180");
        request.Headers["Origin"] = new StringValues(["http://localhost:5180", "http://localhost:5180"]);

        Assert.False(DashboardRequest.HasSameOrigin(request));
    }
}
