using System.Text.Json;
using System.Text.Json.Serialization;

namespace Voxa.Abstractions.Models;

/// <summary>
/// A Mailgun webhook (the JSON format): a signature to check with the webhook signing key, and the event. Only the
/// fields Voxa reads are listed; Mailgun sends many more, which are ignored.
/// </summary>
public sealed class MailgunWebhookRequest
{
    public MailgunSignature? Signature { get; init; }

    [JsonPropertyName("event-data")]
    public MailgunEventData? EventData { get; init; }
}

public sealed class MailgunSignature
{
    public string? Timestamp { get; init; }

    public string? Token { get; init; }

    public string? Signature { get; init; }
}

public sealed class MailgunEventData
{
    /// <summary>For example <c>delivered</c>, <c>failed</c> or <c>rejected</c>.</summary>
    public string? Event { get; init; }

    /// <summary>For <c>failed</c>: <c>temporary</c> (Mailgun tries again) or <c>permanent</c>.</summary>
    public string? Severity { get; init; }

    /// <summary>For example <c>bounce</c> or <c>suppress-bounce</c>.</summary>
    public string? Reason { get; init; }

    /// <summary>The <c>v:</c> variables sent with the mail; Voxa's mail reference is one of them.</summary>
    [JsonPropertyName("user-variables")]
    public Dictionary<string, JsonElement>? UserVariables { get; init; }

    [JsonPropertyName("delivery-status")]
    public MailgunDeliveryStatus? DeliveryStatus { get; init; }

    public MailgunReject? Reject { get; init; }
}

public sealed class MailgunDeliveryStatus
{
    public string? Message { get; init; }

    public string? Description { get; init; }
}

public sealed class MailgunReject
{
    public string? Reason { get; init; }

    public string? Description { get; init; }
}
