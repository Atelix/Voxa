using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Voxa.Abstractions.Models;

namespace Voxa.WebApi.UnitTests.Api;

public sealed class LogoApiTests(TestApi api) : IClassFixture<TestApi>
{
    [Fact]
    public async Task TheLogoIsAnImageThatBrowsersKeepUntilItChanges()
    {
        using var client = api.CreateClient();
        using var signIn = await client.PostAsJsonAsync(new Uri("/api/admin/session", UriKind.Relative), new SignInRequest { Password = TestApi.Password });
        using var none = await client.GetAsync(new Uri("/api/club/logo", UriKind.Relative));
        Assert.Equal(HttpStatusCode.NotFound, none.StatusCode);

        using var saved = await client.PutAsJsonAsync(new Uri("/api/admin/club", UriKind.Relative), Settings("data:image/png;base64,iVBORw0K"));
        saved.EnsureSuccessStatusCode();
        var brand = await client.GetFromJsonAsync<ClubBrandModel>(new Uri("/api/club", UriKind.Relative));
        Assert.StartsWith("/api/club/logo?v=", brand!.LogoUrl, StringComparison.Ordinal);

        using var logo = await client.GetAsync(new Uri(brand.LogoUrl!, UriKind.Relative));
        logo.EnsureSuccessStatusCode();
        Assert.Equal("image/png", logo.Content.Headers.ContentType!.MediaType);
        Assert.Equal([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A], await logo.Content.ReadAsByteArrayAsync());
        Assert.True(logo.Headers.CacheControl!.Public);
        Assert.Equal(TimeSpan.FromDays(365), logo.Headers.CacheControl.MaxAge);
        Assert.Contains("sandbox", logo.Headers.GetValues("Content-Security-Policy").Single(), StringComparison.Ordinal);

        // Without the current version the browser must check again, and an unchanged logo answers 304.
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri("/api/club/logo?v=old", UriKind.Relative));
        request.Headers.IfNoneMatch.Add(logo.Headers.ETag!);
        using var unchanged = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.NotModified, unchanged.StatusCode);
        Assert.True(unchanged.Headers.CacheControl!.NoCache);
    }

    [Fact]
    public async Task JsonIsCompressedWhenTheBrowserAccepts()
    {
        using var client = api.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri("/api/club", UriKind.Relative));
        request.Headers.AcceptEncoding.Add(new StringWithQualityHeaderValue("br"));
        using var response = await client.SendAsync(request);

        response.EnsureSuccessStatusCode();
        Assert.Equal("br", response.Content.Headers.ContentEncoding.Single());
    }

    private static ClubSettingsRequest Settings(string logo) => new()
    {
        ClubName = "Club",
        PrimaryColor = "#231E5B",
        SecondaryColor = "#62CDF6",
        HeadingFont = "Oswald",
        BodyFont = "Hind",
        LogoDataUrl = logo,
        MailFromName = "Club",
        AdvanceVotingMaxDays = 30,
    };
}
