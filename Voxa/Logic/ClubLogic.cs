using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Voxa.Abstractions;
using Voxa.Abstractions.Logic;
using Voxa.Abstractions.Models;
using Voxa.Abstractions.Services;
using Voxa.Persistence.Entity;
using Voxa.Services;

namespace Voxa.Logic;

public sealed class ClubLogic(VoxaContext context, ClubSettingsStore store, ILogoStore logos, IOptions<ImportOptions> import) : IClubLogic
{
    /// <summary>A data URL of a 700 kB image, as base64 adds a third.</summary>
    private const int MaxLogoLength = 960_000;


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
            LogoUrl = logos.Version() is { } version ? $"/api/club/logo?v={version}" : null,
        };
    }

    public async Task<ClubLogoModel> LogoAsync(CancellationToken cancellationToken) =>
        await logos.GetAsync(cancellationToken) ?? throw new ObjectNotFoundException("ClubLogo", ClubSettings.SingletonId);

    public async Task<ClubSettingsModel> GetAsync(CancellationToken cancellationToken) =>
        ToModel(await store.GetAsync(cancellationToken), await logos.GetAsync(cancellationToken));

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
        if (logoUrl?.Length > MaxLogoLength)
        {
            throw new DomainValidationException(Texts.Get("Error.LogoTooLarge"));
        }

        (string ContentType, byte[] Data)? image = logoUrl is null ? null : LogoImage.Parse(logoUrl) ?? throw new DomainValidationException(Texts.Get("Error.LogoType"));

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
        _ = await context.SaveChangesAsync(cancellationToken);
        if (image is { } value)
        {
            await logos.SaveAsync(value.ContentType, value.Data, cancellationToken);
        }
        else
        {
            logos.Delete();
        }

        return ToModel(club, await logos.GetAsync(cancellationToken));
    }

    private ClubSettingsModel ToModel(ClubSettings club, ClubLogoModel? logo) => new()
    {
        ClubName = club.ClubName,
        ContactEmail = club.ContactEmail,
        Language = club.Language,
        PrimaryColor = club.PrimaryColor,
        SecondaryColor = club.SecondaryColor,
        HeadingFont = club.HeadingFont,
        BodyFont = club.BodyFont,
        LogoDataUrl = logo is null ? null : $"data:{logo.ContentType};base64,{Convert.ToBase64String(logo.Data.Span)}",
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
