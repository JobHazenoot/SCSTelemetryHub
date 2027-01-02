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
        var addresses = server.Features.Get<IServerAddressesFeature>()?.Addresses ?? [];
        var bindings = addresses.Select(address => Uri.TryCreate(address, UriKind.Absolute, out var uri) ? uri : null)
            .OfType<Uri>()
            .Where(uri => uri.Scheme == context.Request.Scheme && uri.Port == context.Connection.LocalPort)
            .ToArray();
        if (bindings.Length == 0) return [];

        var candidates = NetworkInterface.GetAllNetworkInterfaces()
            .Where(network => network.OperationalStatus == OperationalStatus.Up &&
                network.NetworkInterfaceType is not (NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel))
            .Select(network => network.GetIPProperties())
            .SelectMany(network => network.UnicastAddresses.Select(unicast => new Candidate(unicast.Address,
                network.GatewayAddresses.Any(gateway => IsLanAddress(gateway.Address)))))
            .Where(candidate => IsLanAddress(candidate.Address))
            .ToArray();

        return SelectAddresses(bindings, candidates)
            .Select(address => new UriBuilder(context.Request.Scheme, address.ToString(),
                context.Connection.LocalPort, "/dashboards.html").Uri.AbsoluteUri)
            .ToArray();
    }

    internal static IPAddress[] SelectAddresses(Uri[] bindings, Candidate[] candidates)
    {
        bool wildcard = bindings.Any(uri => uri.Host is "0.0.0.0" or "[::]");
        if (!wildcard)
            return candidates.Where(candidate => bindings.Any(uri => uri.Host == candidate.Address.ToString()))
                .Select(candidate => candidate.Address).Distinct().ToArray();

        bool hasGateway = candidates.Any(candidate => candidate.HasGateway);
        return candidates.Where(candidate => !hasGateway || candidate.HasGateway)
            .Select(candidate => candidate.Address).Distinct().ToArray();
    }

    private static bool IsLanAddress(IPAddress address) => address.AddressFamily == AddressFamily.InterNetwork &&
        !IPAddress.IsLoopback(address) && !address.Equals(IPAddress.Any);

    internal readonly record struct Candidate(IPAddress Address, bool HasGateway);
}
