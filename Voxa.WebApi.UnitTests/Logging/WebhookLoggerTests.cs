using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Voxa.WebApi.UnitTests.Logging;

public sealed class WebhookLoggerTests
{
    private static readonly ErrorWebhookOptions s_options = new() { Url = "https://logs.example.test/hook", SigningKey = "test-signing-key" };

    [Fact]
    public void IsEnabled_WithoutUrl_ReturnsFalse()
        => Assert.False(new WebhookLogger("Voxa.Tests", "alv.example.org", new ErrorWebhookOptions()).IsEnabled(LogLevel.Critical));

    [Fact]
    public void IsEnabled_WithUrl_OnlyLogsErrors()
    {
        var logger = new WebhookLogger("Voxa.Tests", "alv.example.org", s_options);

        Assert.True(logger.IsEnabled(LogLevel.Error));
        Assert.True(logger.IsEnabled(LogLevel.Critical));
        Assert.False(logger.IsEnabled(LogLevel.Warning));
        Assert.False(logger.IsEnabled(LogLevel.None));
    }

    [Fact]
    public async Task CreateRequest_SignsTimestampAndBody()
    {
        var logger = new WebhookLogger("Voxa.Tests", "alv.example.org", s_options);
        var timestamp = DateTimeOffset.FromUnixTimeSeconds(1_790_000_000);

        using var request = logger.CreateRequest("{\"a\":1}", timestamp);

        Assert.Equal(new Uri("https://logs.example.test/hook"), request.RequestUri);
        Assert.Equal("1790000000", Assert.Single(request.Headers.GetValues("X-Voxa-Timestamp")));
        var expected = Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes("test-signing-key"), Encoding.UTF8.GetBytes("1790000000.{\"a\":1}")));
        Assert.Equal("sha256=" + expected, Assert.Single(request.Headers.GetValues("X-Voxa-Signature")));
        Assert.Equal("{\"a\":1}", await request.Content!.ReadAsStringAsync());
    }

    [Fact]
    public void BuildBody_HasKeevasFieldsInOrder()
    {
        var logger = new WebhookLogger("Voxa.Tests", "alv.example.org", s_options);
        var time = new DateTime(2026, 12, 4, 16, 0, 0, DateTimeKind.Utc);

        var body = logger.BuildBody(LogLevel.Error, new EventId(7, "Boom"), "It failed", new InvalidOperationException("Broken"), time);

        using var json = JsonDocument.Parse(body);
        Assert.Equal(
            ["TimeUtc", "ServerDomain", "Level", "Category", "EventId", "EventName", "Message", "Exception"],
            json.RootElement.EnumerateObject().Select(static p => p.Name));
        Assert.Equal("2026-12-04T16:00:00Z", json.RootElement.GetProperty("TimeUtc").GetString());
        Assert.Equal("alv.example.org", json.RootElement.GetProperty("ServerDomain").GetString());
        Assert.Equal("Error", json.RootElement.GetProperty("Level").GetString());
        Assert.Equal("Voxa.Tests", json.RootElement.GetProperty("Category").GetString());
        Assert.Equal(7, json.RootElement.GetProperty("EventId").GetInt32());
        Assert.Equal("Boom", json.RootElement.GetProperty("EventName").GetString());
        Assert.Equal("It failed", json.RootElement.GetProperty("Message").GetString());
        Assert.StartsWith("System.InvalidOperationException: Broken", json.RootElement.GetProperty("Exception").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public void BuildBody_RedactsPersonalDataAndVotingCodes()
    {
        var logger = new WebhookLogger("Voxa.Tests", "alv.example.org", s_options);
        var exception = new InvalidOperationException("No voter jane.doe@example.com from 203.0.113.7 with code ABCD-EFGH-JKMN");

        var body = logger.BuildBody(LogLevel.Error, new EventId(1), "Mail to jane.doe@example.com (06-12345678) for ABCDEFGHJKMN failed", exception, DateTime.UtcNow);

        Assert.DoesNotContain("jane.doe@example.com", body, StringComparison.Ordinal);
        Assert.DoesNotContain("203.0.113.7", body, StringComparison.Ordinal);
        Assert.DoesNotContain("ABCD-EFGH-JKMN", body, StringComparison.Ordinal);
        Assert.DoesNotContain("ABCDEFGHJKMN", body, StringComparison.Ordinal);
        Assert.DoesNotContain("12345678", body, StringComparison.Ordinal);
        Assert.Contains("[redacted-email]", body, StringComparison.Ordinal);
        Assert.Contains("[redacted-code]", body, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("https://alv.example.org/#code=ABCDEFGHJKMN,PQRSTUVWXYZ2", "https://alv.example.org/#code=[redacted]")]
    [InlineData("code abcd-efgh-jkmn typed in lower case", "code [redacted-code] typed in lower case")]
    [InlineData("Meeting 3f2504e0-4f89-11d3-9a0c-0305e82c3301 not found", "Meeting 3f2504e0-4f89-11d3-9a0c-0305e82c3301 not found")]
    [InlineData("at Voxa.Logic.BallotLogic.VoteAsync() in BallotLogic.cs:line 215", "at Voxa.Logic.BallotLogic.VoteAsync() in BallotLogic.cs:line 215")]
    public void Redact_RemovesCodesButKeepsIdsAndStackTraces(string text, string expected)
        => Assert.Equal(expected, LogRedactor.Redact(text));

    [Fact]
    public void ShouldSend_TheSameErrorOnceAMinute()
    {
        var key = $"Voxa.Tests|{Guid.NewGuid()}";
        var now = DateTimeOffset.UtcNow;

        Assert.True(WebhookLogger.ShouldSend(key, now));
        Assert.False(WebhookLogger.ShouldSend(key, now.AddSeconds(30)));
        Assert.True(WebhookLogger.ShouldSend($"{key}-other", now.AddSeconds(30)));
        Assert.True(WebhookLogger.ShouldSend(key, now.AddMinutes(1)));
    }

    [Theory]
    [InlineData("ftp://logs.example.test/hook", "key")]
    [InlineData("http://logs.example.test/hook", "key")]
    [InlineData("https://logs.example.test/hook", "")]
    public void Validate_InsecureOrUnsignedWebhook_Throws(string webhook, string signingKey)
        => Assert.Throws<InvalidOperationException>(() => new ErrorWebhookOptions { Url = webhook, SigningKey = signingKey }.Validate());

    [Fact]
    public void Validate_WithoutUrl_DoesNotThrow()
        => new ErrorWebhookOptions().Validate();

    [Theory]
    [InlineData("https://alv.example.org", "alv.example.org")]
    [InlineData("https://alv.example.org/stemmen", "alv.example.org")]
    public void ServerDomain_IsThePublicUrlsHost(string publicUrl, string expected)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["App:PublicUrl"] = publicUrl }).Build();

        Assert.Equal(expected, ServerDomain.Resolve(configuration));
    }

    [Fact]
    public void ServerDomain_WithoutPublicUrl_IsTheMachineName()
        => Assert.Equal(Environment.MachineName, ServerDomain.Resolve(new ConfigurationBuilder().Build()));
}
