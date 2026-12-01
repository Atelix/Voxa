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
        var logic = new ClubLogic(services.Context, services.Club, services.Logos, Options.Create(new ImportOptions()));

        _ = await logic.UpdateAsync(Request("data:image/png;base64,AAAA"), CancellationToken.None);
        var brand = await logic.BrandAsync(CancellationToken.None);

        Assert.Equal("H.S.C. De Sittard Condors", brand.ClubName);
        Assert.Equal("#231E5B", brand.PrimaryColor);
        Assert.Equal("Oswald", brand.HeadingFont);
    }

    [Fact]
    public async Task TheLogoGetsANewAddressOnlyWhenItChanges()
    {
        using var services = new TestServices(DateTimeOffset.UtcNow);
        var logic = new ClubLogic(services.Context, services.Club, services.Logos, Options.Create(new ImportOptions()));

        _ = await logic.UpdateAsync(Request("data:image/png;base64,AAAA"), CancellationToken.None);
        var first = (await logic.BrandAsync(CancellationToken.None)).LogoUrl;
        var settings = await logic.UpdateAsync(Request("data:image/png;base64,AAAA"), CancellationToken.None);
        var same = (await logic.BrandAsync(CancellationToken.None)).LogoUrl;
        _ = await logic.UpdateAsync(Request("data:image/webp;base64,AQID"), CancellationToken.None);
        var changed = (await logic.BrandAsync(CancellationToken.None)).LogoUrl;
        var logo = await logic.LogoAsync(CancellationToken.None);

        Assert.Equal("data:image/png;base64,AAAA", settings.LogoDataUrl);
        Assert.NotNull(first);
        Assert.Equal(first, same);
        Assert.NotEqual(first, changed);
        Assert.EndsWith(logo.Version, changed, StringComparison.Ordinal);
        Assert.Equal("image/webp", logo.ContentType);
        Assert.Equal([1, 2, 3], logo.Data.ToArray());
    }

    [Fact]
    public async Task SettingsWithoutALogoSaveBeforeAnyFileExists()
    {
        using var services = new TestServices(DateTimeOffset.UtcNow);
        var logic = new ClubLogic(services.Context, services.Club, services.Logos, Options.Create(new ImportOptions()));

        var saved = await logic.UpdateAsync(Request(null), CancellationToken.None);

        Assert.Null(saved.LogoDataUrl);
        Assert.Null((await logic.BrandAsync(CancellationToken.None)).LogoUrl);
    }

    [Fact]
    public async Task ARemovedLogoIsGone()
    {
        using var services = new TestServices(DateTimeOffset.UtcNow);
        var logic = new ClubLogic(services.Context, services.Club, services.Logos, Options.Create(new ImportOptions()));

        _ = await logic.UpdateAsync(Request("data:image/png;base64,AAAA"), CancellationToken.None);
        _ = await logic.UpdateAsync(Request(null), CancellationToken.None);

        Assert.Null((await logic.BrandAsync(CancellationToken.None)).LogoUrl);
        _ = await Assert.ThrowsAsync<ObjectNotFoundException>(() => logic.LogoAsync(CancellationToken.None));
    }

    [Fact]
    public async Task TheLogoIsAFileInTheStorageFolder()
    {
        using var services = new TestServices(DateTimeOffset.UtcNow);
        var logic = new ClubLogic(services.Context, services.Club, services.Logos, Options.Create(new ImportOptions()));

        _ = await logic.UpdateAsync(Request("data:image/png;base64,AAAA"), CancellationToken.None);
        _ = await logic.UpdateAsync(Request("data:image/jpeg;base64,AQID"), CancellationToken.None);

        var file = Assert.Single(Directory.GetFiles(services.StoragePath));
        Assert.Equal("logo.jpg", Path.GetFileName(file));
        Assert.Equal([1, 2, 3], await File.ReadAllBytesAsync(file));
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
    [InlineData("data:text/html;base64,AAAA")]
    [InlineData("data:image/png;base64,not base64!")]
    public async Task OnlyAnImageDataUrlIsALogo(string logo)
    {
        using var services = new TestServices(DateTimeOffset.UtcNow);
        var logic = new ClubLogic(services.Context, services.Club, services.Logos, Options.Create(new ImportOptions()));

        _ = await Assert.ThrowsAsync<DomainValidationException>(() => logic.UpdateAsync(Request(logo), CancellationToken.None));
    }

    [Fact]
    public async Task ALogoThatIsTooLargeIsRefused()
    {
        using var services = new TestServices(DateTimeOffset.UtcNow);
        var logic = new ClubLogic(services.Context, services.Club, services.Logos, Options.Create(new ImportOptions()));
        var logo = "data:image/png;base64," + new string('A', 1_000_000);

        _ = await Assert.ThrowsAsync<DomainValidationException>(() => logic.UpdateAsync(Request(logo), CancellationToken.None));
    }

    private static ClubSettingsRequest Request(string? logo) => new()
    {
        ClubName = "H.S.C. De Sittard Condors",
        PrimaryColor = "#231e5b",
        SecondaryColor = "#62CDF6",
        HeadingFont = "Oswald",
        BodyFont = "Hind",
        LogoDataUrl = logo,
        MailFromName = "H.S.C. De Sittard Condors",
        AdvanceVotingMaxDays = 30,
    };
}
