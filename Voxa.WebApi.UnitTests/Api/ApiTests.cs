using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Voxa.Abstractions.Models;
using Voxa.Logic;

namespace Voxa.WebApi.UnitTests.Api;

public sealed class ApiTests(TestApi api) : IClassFixture<TestApi>
{
    private readonly HttpClient _client = api.CreateClient();

    [Fact]
    public async Task HealthReportsTheVersion()
    {
        using var response = await _client.GetAsync(new Uri("/api/health", UriKind.Relative));

        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("1.2.3", body.RootElement.GetProperty("version").GetString());
        Assert.Equal("1.2.3", response.Headers.GetValues(AppVersion.HeaderName).Single());
    }

    [Fact]
    public async Task TheBoardPagesNeedASignIn()
    {
        using var client = api.CreateClient();
        using var response = await client.GetAsync(new Uri("/api/admin/meetings", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AWrongPasswordIsRefusedAndTheRightOneSignsIn()
    {
        using var client = api.CreateClient();
        using var wrong = await client.PostAsJsonAsync(new Uri("/api/admin/session", UriKind.Relative), new SignInRequest { Password = "fout" });
        using var right = await client.PostAsJsonAsync(new Uri("/api/admin/session", UriKind.Relative), new SignInRequest { Password = TestApi.Password });
        using var list = await client.GetAsync(new Uri("/api/admin/meetings", UriKind.Relative));

        Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);
        right.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
    }

    [Fact]
    public async Task TheClubBrandIsPublicAndEnumsAreStrings()
    {
        using var brand = await _client.GetAsync(new Uri("/api/club", UriKind.Relative));
        brand.EnsureSuccessStatusCode();

        using var client = api.CreateClient();
        using var signIn = await client.PostAsJsonAsync(new Uri("/api/admin/session", UriKind.Relative), new SignInRequest { Password = TestApi.Password });
        using var settings = await client.GetAsync(new Uri("/api/admin/club", UriKind.Relative));
        using var body = JsonDocument.Parse(await settings.Content.ReadAsStringAsync());
        Assert.Equal("Guardian", body.RootElement.GetProperty("minorVoting").GetString());
    }

    [Fact]
    public async Task AnUnknownCodeIsNotFoundAndTooManyAreRateLimited()
    {
        using var client = api.CreateClient();
        for (var i = 0; i < BallotLogic.AddressFailures; i++)
        {
            using var unknown = await client.PostAsJsonAsync(new Uri("/api/ballot/session", UriKind.Relative), new BallotCodeRequest { Code = "AAAA-AAAA-AAAA" });
            Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        }

        using var limited = await client.PostAsJsonAsync(new Uri("/api/ballot/session", UriKind.Relative), new BallotCodeRequest { Code = "AAAA-AAAA-AAAA" });

        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        Assert.True(limited.Headers.RetryAfter is not null);
    }

    [Fact]
    public async Task TheRateLimitFollowsTheClientBehindTraefikAndCloudflare()
    {
        // Traefik (Docker network) forwards for a Cloudflare edge, which forwards for the client. A value the client put
        // in front of the chain itself, or in CF-Connecting-IP, does not change who it is.
        async Task<HttpStatusCode> TryAsync(string forwardedFor)
        {
            using var client = api.CreateClient();
            using var request = new HttpRequestMessage(HttpMethod.Post, new Uri("/api/ballot/session", UriKind.Relative))
            {
                Content = JsonContent.Create(new BallotCodeRequest { Code = "AAAA-AAAA-AAAA" }),
            };
            request.Headers.Add(TestApi.ClientAddressHeader, "172.18.0.5");
            request.Headers.Add("X-Forwarded-For", forwardedFor);
            request.Headers.Add("CF-Connecting-IP", Guid.NewGuid().ToString("N")[..8]);
            using var response = await client.SendAsync(request);
            return response.StatusCode;
        }

        for (var i = 0; i < BallotLogic.AddressFailures; i++)
        {
            Assert.Equal(HttpStatusCode.NotFound, await TryAsync($"192.0.2.{i}, 203.0.113.9, 162.158.{i}.1"));
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, await TryAsync("203.0.113.9, 172.64.0.1"));
        Assert.Equal(HttpStatusCode.NotFound, await TryAsync("203.0.113.10, 172.64.0.1"));
    }
}
