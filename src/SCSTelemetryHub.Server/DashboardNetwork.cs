using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;

namespace SCSTelemetryHub.Server;

internal static class DashboardNetwork
{
    public static string[] GetUrls(HttpContext context, IServer server)
    {
        var addresses = server.Features.Get<IServerAddressesFeature>()?.Addresses;
        if (addresses is null || !addresses.Any(address =>
            Uri.TryCreate(address, UriKind.Absolute, out var uri) &&
            (uri.Host == "0.0.0.0" || uri.Host == "[::]")))
            return [];

        return NetworkInterface.GetAllNetworkInterfaces()
            .Where(network => network.OperationalStatus == OperationalStatus.Up &&
                network.NetworkInterfaceType is not (NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel))
            .Select(network => network.GetIPProperties())
            .OrderByDescending(network => network.GatewayAddresses.Any(gateway =>
                gateway.Address.AddressFamily == AddressFamily.InterNetwork &&
                !gateway.Address.Equals(IPAddress.Any)))
            .SelectMany(network => network.UnicastAddresses)
            .Select(unicast => unicast.Address)
            .Where(address => address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(address))
            .Distinct()
            .Select(address => new UriBuilder(context.Request.Scheme, address.ToString(),
                context.Connection.LocalPort, "/dashboards.html").Uri.AbsoluteUri)
            .ToArray();
    }
}
