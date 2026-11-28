using System.Net;
using System.Net.Sockets;
using Microsoft.AspNetCore.Http;
using Voxa.Abstractions.Services;

namespace Voxa.Services;

/// <summary>
/// Reads the client's address from the connection, after the forwarded-headers middleware has put the real client
/// there. That middleware only believes X-Forwarded-For from the reverse proxy, and the proxy only keeps it from
/// Cloudflare, so a client cannot choose its own address. Headers the client can set (CF-Connecting-IP, a device id)
/// are not used: a script would send a new value with every request.
/// </summary>
public sealed class ClientIdentity(IHttpContextAccessor accessor) : IClientIdentity
{
    public string Address => Prefix(64);

    public string Network => Prefix(48);

    private string Prefix(int ipv6Bits)
    {
        var address = accessor.HttpContext?.Connection.RemoteIpAddress;
        return address is null ? "unknown" : Describe(address, ipv6Bits);
    }

    /// <summary>An IPv4 address as is; an IPv6 address as its network of <paramref name="ipv6Bits"/> bits.</summary>
    public static string Describe(IPAddress address, int ipv6Bits)
    {
        ArgumentNullException.ThrowIfNull(address);
        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        if (address.AddressFamily != AddressFamily.InterNetworkV6)
        {
            return address.ToString();
        }

        var bytes = address.GetAddressBytes();
        for (var i = 0; i < bytes.Length; i++)
        {
            var keep = Math.Clamp(ipv6Bits - (i * 8), 0, 8);
            bytes[i] &= (byte)(0xFF << (8 - keep));
        }

        return $"{new IPAddress(bytes)}/{ipv6Bits}";
    }
}
