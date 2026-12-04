namespace Voxa.WebApi;

/// <summary>Posts error logs to <see cref="ErrorWebhookOptions.Url"/>; see <see cref="WebhookLogger"/>.</summary>
public sealed class WebhookLoggerProvider(string serverDomain, ErrorWebhookOptions options) : ILoggerProvider
{
    public ILogger CreateLogger(string categoryName) => new WebhookLogger(categoryName, serverDomain, options);

    public void Dispose()
    {
    }
}
