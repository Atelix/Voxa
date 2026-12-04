namespace Voxa.WebApi;

/// <summary>Resolves the domain this instance serves, so error logs show which server they come from.</summary>
public static class ServerDomain
{
    public static string Resolve(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        // App:PublicUrl is the voting page's address, e.g. https://alv.sittardcondors.nl.
        return Uri.TryCreate(configuration["App:PublicUrl"], UriKind.Absolute, out var publicUrl) && !publicUrl.IsLoopback
            ? publicUrl.Host
            : Environment.MachineName;
    }
}
