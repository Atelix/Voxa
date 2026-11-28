using Voxa.Abstractions.Services;

namespace Voxa.Services;

/// <summary>The rate-limit keys of a client: its address and, twice as loose, the wider network it can move around in.</summary>
public static class AttemptKeys
{
    public static IReadOnlyList<AttemptKey> For(IClientIdentity client, string scope, int perAddress)
    {
        ArgumentNullException.ThrowIfNull(client);
        return
        [
            new AttemptKey($"{scope}:address:{client.Address}", perAddress),
            new AttemptKey($"{scope}:network:{client.Network}", perAddress * 2),
        ];
    }
}
