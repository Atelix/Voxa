namespace Voxa.Persistence.Entity;

/// <summary>
/// The club's logo, kept apart from <see cref="ClubSettings"/> so reading the settings never loads the image. The app
/// shows it from its own address (api/club/logo), which browsers cache until <see cref="Version"/> changes.
/// </summary>
public class ClubLogo
{
    public int Id { get; set; } = ClubSettings.SingletonId;

    /// <summary>The logo as a data URL (PNG, JPEG, SVG or WebP), as the board uploaded it.</summary>
    public required string DataUrl { get; set; }

    /// <summary>A new value for every new image, so the logo's address changes and browsers fetch it again.</summary>
    public Guid Version { get; set; }
}
