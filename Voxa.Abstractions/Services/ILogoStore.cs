using Voxa.Abstractions.Models;

namespace Voxa.Abstractions.Services;

/// <summary>Keeps the club's logo as a file on the server, outside the database.</summary>
public interface ILogoStore
{
    /// <summary>The logo's version (changes with every new image), or null without a logo. Does not read the image.</summary>
    string? Version();

    /// <summary>The logo, or null without one.</summary>
    Task<ClubLogoModel?> GetAsync(CancellationToken cancellationToken);

    /// <summary>Stores the image as the logo; an unchanged image keeps its version.</summary>
    Task SaveAsync(string contentType, ReadOnlyMemory<byte> data, CancellationToken cancellationToken);

    void Delete();
}
