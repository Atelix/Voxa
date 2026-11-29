using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace Voxa.WebApi.UnitTests.Api;

/// <summary>The Mailgun webhook takes signed events only, in Mailgun's JSON format.</summary>
public sealed class MailEventsApiTests(TestApi api) : IClassFixture<TestApi>
{
    private static readonly Uri s_webhook = new("/api/mail/mailgun", UriKind.Relative);
    private readonly HttpClient _client = api.CreateClient();

    [Fact]
    public async Task ASignedEventIsAcceptedEvenForAnUnknownMail()
    {
        using var response = await PostAsync(Sign(TestApi.WebhookKey));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task AnEventSignedWithAnotherKeyIsForbidden()
    {
        using var response = await PostAsync(Sign("another-key"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private async Task<HttpResponseMessage> PostAsync(string signature)
    {
        var json = $$"""
            {
              "signature": { "timestamp": "1798797600", "token": "abc123", "signature": "{{signature}}" },
              "event-data": {
                "event": "failed",
                "severity": "permanent",
                "recipient": "lid@example.org",
                "user-variables": { "voxa-mail": "{{Guid.NewGuid():N}}" },
                "delivery-status": { "code": 550, "message": "No such user", "description": "" }
              }
            }
            """;
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        return await _client.PostAsync(s_webhook, content);
    }

    private static string Sign(string key) =>
        Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(key), Encoding.UTF8.GetBytes("1798797600abc123")));
}
