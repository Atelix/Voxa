namespace Voxa.WebApi;

/// <summary>
/// Where error logs are posted outside Development (an n8n webhook), and the key used to sign each request.
/// </summary>
public sealed class ErrorWebhookOptions
{
    public const string Section = "ErrorWebhook";

    /// <summary>HTTPS endpoint that receives error logs. Webhook logging is off while this is empty.</summary>
    public string? Url { get; set; }

    /// <summary>Shared secret for the <c>X-Voxa-Signature</c> HMAC-SHA256 header.</summary>
    public string? SigningKey { get; set; }

    public bool IsEnabled => !string.IsNullOrWhiteSpace(Url);

    /// <summary>Throws when a webhook URL is set without HTTPS or without a signing key.</summary>
    public void Validate()
    {
        if (!IsEnabled)
        {
            return;
        }

        if (!Uri.TryCreate(Url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
        {
            throw new InvalidOperationException($"{Section}:Url must be an absolute https URL.");
        }

        if (string.IsNullOrWhiteSpace(SigningKey))
        {
            throw new InvalidOperationException($"{Section}:SigningKey is required when {Section}:Url is set.");
        }
    }
}
