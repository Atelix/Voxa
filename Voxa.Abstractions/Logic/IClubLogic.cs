using Voxa.Abstractions.Models;

namespace Voxa.Abstractions.Logic;

/// <summary>The club this installation serves. Until the board saves settings, neutral defaults apply.</summary>
public interface IClubLogic
{
    Task<ClubBrandModel> BrandAsync(CancellationToken cancellationToken);

    /// <exception cref="ObjectNotFoundException">The club has no logo.</exception>
    Task<ClubLogoModel> LogoAsync(CancellationToken cancellationToken);

    Task<ClubSettingsModel> GetAsync(CancellationToken cancellationToken);

    /// <summary>Saves every setting except the logo, which has its own calls.</summary>
    /// <exception cref="DomainValidationException">A font is not bundled, or the language is unknown.</exception>
    Task<ClubSettingsModel> UpdateAsync(ClubSettingsRequest request, CancellationToken cancellationToken);

    /// <summary>Replaces the logo with a PNG, JPEG, SVG or WebP image.</summary>
    /// <exception cref="DomainValidationException">The file is not one of those images, or it is too large.</exception>
    Task<ClubSettingsModel> SetLogoAsync(string contentType, byte[] data, CancellationToken cancellationToken);

    Task<ClubSettingsModel> DeleteLogoAsync(CancellationToken cancellationToken);
}
