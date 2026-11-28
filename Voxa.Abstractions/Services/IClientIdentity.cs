namespace Voxa.Abstractions.Services;

/// <summary>Who is calling, as far as rate limiting needs to know. Nothing of it is stored.</summary>
public interface IClientIdentity
{
    /// <summary>
    /// The client's address as rate limiting counts it: an IPv4 address, or the /64 network of an IPv6 address, because
    /// one connection gets a whole /64 and can pick any address in it.
    /// </summary>
    string Address { get; }

    /// <summary>The wider network the client can move around in: the /48 of an IPv6 address; for IPv4 the address.</summary>
    string Network { get; }
}
