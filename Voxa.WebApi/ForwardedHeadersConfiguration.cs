using System.Net;
using Microsoft.AspNetCore.HttpOverrides;

namespace Voxa.WebApi;

/// <summary>
/// The API runs behind a reverse proxy (Traefik in docker-compose-production.yml), which itself runs behind Cloudflare.
/// Forwarded headers are trusted from the private ranges Docker networks use and from the networks listed in
/// <c>ForwardedHeaders:KnownNetworks</c> (Cloudflare's, in appsettings.json). The address is followed back through at
/// most two trusted hops (Traefik, then Cloudflare), so the connection's address is the real client: Traefik only keeps
/// an X-Forwarded-For that comes from Cloudflare, so a client that reaches the server directly cannot choose its address.
/// </summary>
public static class ForwardedHeadersConfiguration
{
    private static readonly string[] s_dockerNetworks = ["10.0.0.0/8", "172.16.0.0/12", "192.168.0.0/16"];

    public static IServiceCollection AddVoxaForwardedHeaders(this IServiceCollection services, IConfiguration configuration)
    {
        var extra = configuration.GetSection("ForwardedHeaders:KnownNetworks").Get<string[]>() ?? [];
        return services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.ForwardLimit = 2;
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
            foreach (var network in s_dockerNetworks.Concat(extra))
            {
                options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
            }

            options.KnownProxies.Add(IPAddress.Loopback);
            options.KnownProxies.Add(IPAddress.IPv6Loopback);
        });
    }
}
