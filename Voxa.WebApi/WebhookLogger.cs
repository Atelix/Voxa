using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Voxa.WebApi;

/// <summary>
/// Posts every error log as signed JSON to the error webhook (n8n), with personal data and voting codes removed. The
/// payload has the same shape as Keeva's error logs, so the same kind of n8n workflow can store and triage them.
/// Sending is best effort: a failure is written to the console and never raises another error.
/// </summary>
public sealed class WebhookLogger(string category, string serverDomain, ErrorWebhookOptions options) : ILogger
{
    public const string TimestampHeader = "X-Voxa-Timestamp";
    public const string SignatureHeader = "X-Voxa-Signature";

    private static readonly HttpClient s_client = new() { Timeout = TimeSpan.FromSeconds(10) };
    private static readonly TimeSpan s_repeatWindow = TimeSpan.FromMinutes(1);
    private static readonly ConcurrentDictionary<string, DateTimeOffset> s_lastSent = new(StringComparer.Ordinal);

    IDisposable? ILogger.BeginScope<TState>(TState state) => null;

    public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Error && logLevel != LogLevel.None && options.IsEnabled;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        ArgumentNullException.ThrowIfNull(formatter);
        if (!IsEnabled(logLevel))
        {
            return;
        }

        var message = formatter(state, exception);
        if (!ShouldSend($"{category}|{exception?.GetType().FullName}|{message}", DateTimeOffset.UtcNow))
        {
            return;
        }

        _ = SendAsync(BuildBody(logLevel, eventId, message, exception, DateTime.UtcNow));
    }

    /// <summary>
    /// Sends the same error (category, exception type and message) at most once a minute, so an error that repeats in
    /// a loop does not flood the webhook.
    /// </summary>
    public static bool ShouldSend(string key, DateTimeOffset now)
    {
        if (s_lastSent.Count > 1000)
        {
            foreach (var entry in s_lastSent)
            {
                if (now - entry.Value >= s_repeatWindow)
                {
                    _ = s_lastSent.TryRemove(entry);
                }
            }
        }

        var sent = false;
        _ = s_lastSent.AddOrUpdate(key,
            _ =>
            {
                sent = true;
                return now;
            },
            (_, last) =>
            {
                sent = now - last >= s_repeatWindow;
                return sent ? now : last;
            });
        return sent;
    }

    /// <summary>
    /// Builds the signed webhook request. The signature is the hex HMAC-SHA256 of "{timestamp}.{body}", so the receiver
    /// can reject forged and replayed log entries.
    /// </summary>
    public HttpRequestMessage CreateRequest(string body, DateTimeOffset timestamp)
    {
        var unixTimestamp = timestamp.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        var request = new HttpRequestMessage(HttpMethod.Post, options.Url)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        };
        request.Headers.Add(TimestampHeader, unixTimestamp);
        request.Headers.Add(SignatureHeader, "sha256=" + Sign(options.SigningKey ?? string.Empty, unixTimestamp, body));
        return request;
    }

    public static string Sign(string signingKey, string timestamp, string body)
    {
        var hash = HMACSHA256.HashData(Encoding.UTF8.GetBytes(signingKey), Encoding.UTF8.GetBytes($"{timestamp}.{body}"));
        return Convert.ToHexStringLower(hash);
    }

    /// <summary>The JSON body: the same fields, in the same order, as Keeva's error logs.</summary>
    public string BuildBody(LogLevel level, EventId eventId, string message, Exception? exception, DateTime timeUtc)
    {
        var payload = new
        {
            TimeUtc = timeUtc,
            ServerDomain = serverDomain,
            Level = level.ToString(),
            Category = category,
            EventId = eventId.Id,
            EventName = eventId.Name,
            Message = LogRedactor.Redact(message),
            Exception = LogRedactor.Redact(exception?.ToString()),
        };
        return JsonSerializer.Serialize(payload);
    }

    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "Error reporting must never raise another error.")]
    private async Task SendAsync(string body)
    {
        try
        {
            using var request = CreateRequest(body, DateTimeOffset.UtcNow);
            using var response = await s_client.SendAsync(request).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                Console.Error.WriteLine($"Error webhook answered {(int)response.StatusCode}.");
            }
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine($"Error webhook failed: {exception.GetType().Name}: {exception.Message}");
        }
    }
}
