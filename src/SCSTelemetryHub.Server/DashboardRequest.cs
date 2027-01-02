using System.Net;

namespace SCSTelemetryHub.Server;

internal static class DashboardRequest
{
    public static bool HasLocalHost(HttpContext context)
    {
        var host = context.Request.Host;
        var local = context.Connection.LocalIpAddress;
        int defaultPort = context.Request.IsHttps ? 443 : 80;
        if (!host.HasValue || local is null || (host.Port ?? defaultPort) != context.Connection.LocalPort)
            return false;

        if (string.Equals(host.Host, "localhost", StringComparison.OrdinalIgnoreCase))
            return IPAddress.IsLoopback(Normalize(local)) &&
                context.Connection.RemoteIpAddress is { } remote && IPAddress.IsLoopback(Normalize(remote));

        return IPAddress.TryParse(host.Host, out var address) && Normalize(address).Equals(Normalize(local));
    }

    public static bool HasSameOrigin(HttpRequest request)
    {
        if (!request.Headers.TryGetValue("Origin", out var origins))
            return true; // Non-browser API clients need not send Origin.

        if (origins.Count != 1)
            return false;

        var uri = new UriBuilder(request.Scheme, request.Host.Host, request.Host.Port ?? -1);
        return string.Equals(origins[0], uri.Uri.GetLeftPart(UriPartial.Authority), StringComparison.OrdinalIgnoreCase);
    }

    private static IPAddress Normalize(IPAddress address) => address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;
}
