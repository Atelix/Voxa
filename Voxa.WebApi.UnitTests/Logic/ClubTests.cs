using Microsoft.Extensions.Options;
using Voxa.Abstractions;
using Voxa.Abstractions.Models;
using Voxa.Logic;
using Voxa.Services;

namespace Voxa.WebApi.UnitTests.Logic;

public sealed class ClubTests
{
    [Fact]
    public async Task SettingsAreSavedAndTheBrandIsPublic()
    {
        using var services = new TestServices(DateTimeOffset.UtcNow);
        var logic = Logic(services);

        _ = await logic.UpdateAsync(Request(), CancellationToken.None);
        var brand = await logic.BrandAsync(CancellationToken.None);

        Assert.Equal("H.S.C. De Sittard Condors", brand.ClubName);
        Assert.Equal("#231E5B", brand.PrimaryColor);
        Assert.Equal("Oswald", brand.HeadingFont);
    }

    private static readonly byte[] s_png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A];
    private static readonly byte[] s_jpeg = [0xFF, 0xD8, 0xFF, 0xE0];
    private static readonly byte[] s_webp = [.. "RIFF"u8, 0, 0, 0, 0, .. "WEBP"u8];

    [Fact]
    public async Task TheLogoGetsANewAddressOnlyWhenItChanges()
    {
        using var services = new TestServices(DateTimeOffset.UtcNow);
        var logic = Logic(services);

        var first = (await logic.SetLogoAsync("image/png", s_png, CancellationToken.None)).LogoUrl;
        var same = (await logic.SetLogoAsync("image/png", s_png, CancellationToken.None)).LogoUrl;
        var changed = (await logic.SetLogoAsync("image/webp", s_webp, CancellationToken.None)).LogoUrl;
        var logo = await logic.LogoAsync(CancellationToken.None);

        Assert.NotNull(first);
        Assert.Equal(first, same);
        Assert.NotEqual(first, changed);
        Assert.Equal(changed, (await logic.BrandAsync(CancellationToken.None)).LogoUrl);
        Assert.EndsWith(logo.Version, changed, StringComparison.Ordinal);
        Assert.Equal("image/webp", logo.ContentType);
        Assert.Equal(s_webp, logo.Data.ToArray());
    }

    [Fact]
    public async Task SavingTheSettingsKeepsTheLogo()
    {
        using var services = new TestServices(DateTimeOffset.UtcNow);
        var logic = Logic(services);

        var withLogo = await logic.SetLogoAsync("image/png", s_png, CancellationToken.None);
        var saved = await logic.UpdateAsync(Request(), CancellationToken.None);

        Assert.Equal(withLogo.LogoUrl, saved.LogoUrl);
        Assert.NotNull(saved.LogoUrl);
    }

    [Fact]
    public async Task ARemovedLogoIsGone()
    {
        using var services = new TestServices(DateTimeOffset.UtcNow);
        var logic = Logic(services);

        _ = await logic.SetLogoAsync("image/png", s_png, CancellationToken.None);
        var settings = await logic.DeleteLogoAsync(CancellationToken.None);

        Assert.Null(settings.LogoUrl);
        Assert.Null((await logic.BrandAsync(CancellationToken.None)).LogoUrl);
        _ = await Assert.ThrowsAsync<ObjectNotFoundException>(() => logic.LogoAsync(CancellationToken.None));
    }

    [Fact]
    public async Task TheLogoIsAFileInTheStorageFolder()
    {
        using var services = new TestServices(DateTimeOffset.UtcNow);
        var logic = Logic(services);

        _ = await logic.SetLogoAsync("image/png", s_png, CancellationToken.None);
        _ = await logic.SetLogoAsync("image/jpeg", s_jpeg, CancellationToken.None);

        var file = Assert.Single(Directory.GetFiles(services.StoragePath));
        Assert.Equal("logo.jpg", Path.GetFileName(file));
        Assert.Equal(s_jpeg, await File.ReadAllBytesAsync(file));
    }

    [Fact]
    public async Task ALogoStillInTheDatabaseMovesToTheFileOnce()
    {
        using var services = new TestServices(DateTimeOffset.UtcNow);
        var club = ClubSettingsStore.Defaults();
        club.LogoDataUrl = "data:image/png;base64,AQID";
        _ = services.Context.ClubSettings.Add(club);
        _ = await services.Context.SaveChangesAsync();

        await LogoImage.MoveDatabaseLogoAsync(services.Context, services.Logos, CancellationToken.None);
        var moved = await services.Logos.GetAsync(CancellationToken.None);
        services.Logos.Delete();
        await LogoImage.MoveDatabaseLogoAsync(services.Context, services.Logos, CancellationToken.None);

        Assert.Equal("image/png", moved!.ContentType);
        Assert.Equal([1, 2, 3], moved.Data.ToArray());
        Assert.Null((await services.Club.GetAsync(CancellationToken.None)).LogoDataUrl);
        // A logo the board removed later is not brought back.
        Assert.Null(services.Logos.Version());
    }

    [Theory]
    [InlineData("text/html")]
    [InlineData("image/png")]
    [InlineData("image/gif")]
    public async Task OnlyAnImageOfItsOwnTypeIsALogo(string contentType)
    {
        using var services = new TestServices(DateTimeOffset.UtcNow);
        var logic = Logic(services);

        // JPEG bytes: not HTML, not a PNG, and GIF is not offered.
        _ = await Assert.ThrowsAsync<DomainValidationException>(() => logic.SetLogoAsync(contentType, contentType == "image/gif" ? "GIF89a"u8.ToArray() : s_jpeg, CancellationToken.None));
    }

    [Fact]
    public async Task ALogoThatIsTooLargeIsRefused()
    {
        using var services = new TestServices(DateTimeOffset.UtcNow);
        var logic = Logic(services);
        var logo = new byte[ClubLogic.MaxLogoBytes + 1];
        s_png.CopyTo(logo, 0);

        _ = await Assert.ThrowsAsync<DomainValidationException>(() => logic.SetLogoAsync("image/png", logo, CancellationToken.None));
    }

    private static ClubLogic Logic(TestServices services) =>
        new(services.Context, services.Club, services.Logos, Options.Create(new ImportOptions()));

    private static ClubSettingsRequest Request() => new()
    {
        ClubName = "H.S.C. De Sittard Condors",
        PrimaryColor = "#231e5b",
        SecondaryColor = "#62CDF6",
        HeadingFont = "Oswald",
        BodyFont = "Hind",
        MailFromName = "H.S.C. De Sittard Condors",
        AdvanceVotingMaxDays = 30,
    };
}
