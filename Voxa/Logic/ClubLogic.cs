using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Voxa.Abstractions;
using Voxa.Abstractions.Logic;
using Voxa.Abstractions.Models;
using Voxa.Persistence.Entity;
using Voxa.Services;

namespace Voxa.Logic;

public sealed class ClubLogic(VoxaContext context, ClubSettingsStore store, IOptions<ImportOptions> import) : IClubLogic
{
    /// <summary>A data URL of a 700 kB image, as base64 adds a third.</summary>
    private const int MaxLogoLength = 960_000;

    private static readonly string[] s_logoTypes = ["data:image/png;base64,", "data:image/jpeg;base64,", "data:image/svg+xml;base64,", "data:image/webp;base64,"];

    public async Task<ClubBrandModel> BrandAsync(CancellationToken cancellationToken)
    {
        var club = await store.GetAsync(cancellationToken);
        return new ClubBrandModel
        {
            ClubName = club.ClubName,
            ContactEmail = club.ContactEmail,
            Language = club.Language,
            PrimaryColor = club.PrimaryColor,
            SecondaryColor = club.SecondaryColor,
            HeadingFont = club.HeadingFont,
            BodyFont = club.BodyFont,
            LogoUrl = await context.ClubLogos.AsNoTracking().Select(static l => (Guid?)l.Version).FirstOrDefaultAsync(cancellationToken) is { } version
                ? $"/api/club/logo?v={version:N}"
                : null,
        };
    }

    public async Task<ClubLogoModel> LogoAsync(CancellationToken cancellationToken)
    {
        var logo = await context.ClubLogos.AsNoTracking().FirstOrDefaultAsync(cancellationToken)
                   ?? throw new ObjectNotFoundException(nameof(ClubLogo), ClubSettings.SingletonId);
        // Only valid images are saved (UpdateAsync), so a stored logo always parses.
        var (contentType, data) = ParseLogo(logo.DataUrl) ?? throw new ObjectNotFoundException(nameof(ClubLogo), ClubSettings.SingletonId);
        return new ClubLogoModel { ContentType = contentType, Data = data, Version = logo.Version.ToString("N") };
    }

    public async Task<ClubSettingsModel> GetAsync(CancellationToken cancellationToken)
    {
        var logo = await context.ClubLogos.AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        return ToModel(await store.GetAsync(cancellationToken), logo);
    }

    public async Task<ClubSettingsModel> UpdateAsync(ClubSettingsRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!ClubSettingsStore.Fonts.Contains(request.HeadingFont) || !ClubSettingsStore.Fonts.Contains(request.BodyFont))
        {
            throw new DomainValidationException(Texts.Format("Error.FontInvalid", string.Join(", ", ClubSettingsStore.Fonts)));
        }

        var language = Mapping.Clean(request.Language) ?? Languages.Default;
        if (!Languages.IsSupported(language))
        {
            throw new DomainValidationException(Texts.Format("Error.LanguageInvalid", string.Join(", ", Languages.Supported)));
        }

        var logoUrl = Mapping.Clean(request.LogoDataUrl);
        if (logoUrl is not null && ParseLogo(logoUrl) is null)
        {
            throw new DomainValidationException(Texts.Get("Error.LogoType"));
        }

        if (logoUrl?.Length > MaxLogoLength)
        {
            throw new DomainValidationException(Texts.Get("Error.LogoTooLarge"));
        }

        var club = await context.ClubSettings.FirstOrDefaultAsync(cancellationToken);
        if (club is null)
        {
            club = ClubSettingsStore.Defaults();
            _ = context.ClubSettings.Add(club);
        }

        club.ClubName = Mapping.Clean(request.ClubName) ?? throw new DomainValidationException(Texts.Get("Error.ClubNameRequired"));
        club.ContactEmail = Mapping.Clean(request.ContactEmail);
        club.Language = language;
        club.PrimaryColor = request.PrimaryColor.ToUpperInvariant();
        club.SecondaryColor = request.SecondaryColor.ToUpperInvariant();
        club.HeadingFont = request.HeadingFont;
        club.BodyFont = request.BodyFont;
        club.MailFromName = Mapping.Clean(request.MailFromName) ?? club.ClubName;
        club.MailFromAddress = Mapping.Clean(request.MailFromAddress);
        club.MailReplyTo = Mapping.Clean(request.MailReplyTo);
        club.AdvanceVotingMaxDays = request.AdvanceVotingMaxDays;
        club.AdvanceVotingArticle = Mapping.Clean(request.AdvanceVotingArticle);
        club.MinorVoting = request.MinorVoting;
        club.AdultAge = request.AdultAge;
        var logo = await SetLogoAsync(logoUrl, cancellationToken);
        _ = await context.SaveChangesAsync(cancellationToken);
        return ToModel(club, logo);
    }

    /// <summary>The content type and bytes of an image data URL, or null when it is not one of the allowed images.</summary>
    private static (string ContentType, byte[] Data)? ParseLogo(string dataUrl)
    {
        var prefix = s_logoTypes.FirstOrDefault(t => dataUrl.StartsWith(t, StringComparison.Ordinal));
        if (prefix is null)
        {
            return null;
        }

        var base64 = dataUrl.AsSpan(prefix.Length);
        var data = new byte[base64.Length * 3 / 4];
        if (base64.IsEmpty || !Convert.TryFromBase64Chars(base64, data, out var written))
        {
            return null;
        }

        return (prefix["data:".Length..prefix.IndexOf(';', StringComparison.Ordinal)], data[..written]);
    }

    /// <summary>Stores the logo, with a new version only when the image changed, so browsers keep an unchanged one.</summary>
    private async Task<ClubLogo?> SetLogoAsync(string? dataUrl, CancellationToken cancellationToken)
    {
        var logo = await context.ClubLogos.FirstOrDefaultAsync(cancellationToken);
        if (dataUrl is null)
        {
            if (logo is not null)
            {
                _ = context.ClubLogos.Remove(logo);
            }

            return null;
        }

        if (logo is null)
        {
            logo = new ClubLogo { DataUrl = dataUrl, Version = Guid.NewGuid() };
            _ = context.ClubLogos.Add(logo);
        }
        else if (!string.Equals(logo.DataUrl, dataUrl, StringComparison.Ordinal))
        {
            logo.DataUrl = dataUrl;
            logo.Version = Guid.NewGuid();
        }

        return logo;
    }

    private ClubSettingsModel ToModel(ClubSettings club, ClubLogo? logo) => new()
    {
        ClubName = club.ClubName,
        ContactEmail = club.ContactEmail,
        Language = club.Language,
        PrimaryColor = club.PrimaryColor,
        SecondaryColor = club.SecondaryColor,
        HeadingFont = club.HeadingFont,
        BodyFont = club.BodyFont,
        LogoDataUrl = logo?.DataUrl,
        MailFromName = club.MailFromName,
        MailFromAddress = club.MailFromAddress,
        MailReplyTo = club.MailReplyTo,
        AdvanceVotingMaxDays = club.AdvanceVotingMaxDays,
        AdvanceVotingArticle = club.AdvanceVotingArticle,
        MinorVoting = club.MinorVoting,
        AdultAge = club.AdultAge,
        ImportApiConfigured = import.Value.IsConfigured,
        AvailableFonts = ClubSettingsStore.Fonts,
    };
}
