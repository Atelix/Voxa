using System.Net;
using System.Net.Http.Json;

namespace Voxa.WebApi.UnitTests.Api;

/// <summary>The PWA reports browser errors without signing in; malformed reports are refused.</summary>
public sealed class ClientErrorsApiTests(TestApi api) : IClassFixture<TestApi>
{
    private static readonly Uri s_endpoint = new("/api/client-errors", UriKind.Relative);
    private readonly HttpClient _client = api.CreateClient();

    [Fact]
    public async Task AnyoneCanReportAnError()
    {
        using var response = await _client.PostAsJsonAsync(s_endpoint, new { message = "TypeError: x is undefined", source = "window", route = "/" });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task AReportWithoutAMessageIsRefused()
    {
        using var response = await _client.PostAsJsonAsync(s_endpoint, new { source = "window" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ATooLongMessageIsRefused()
    {
        using var response = await _client.PostAsJsonAsync(s_endpoint, new { message = new string('x', 1001) });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
