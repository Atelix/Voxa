using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Voxa.Abstractions;
using Voxa.Abstractions.Logic;
using Voxa.Abstractions.Models;
using Voxa.Persistence.Entity;
using Voxa.Services;

namespace Voxa.Logic;

/// <summary>
/// Mailgun's delivery events. An event finds its mail through the random reference that went out with it, never
/// through the code, and only the latest state per voter is kept, without a time, so the events say nothing about the
/// order in which the mails (and therefore the codes) went out.
/// </summary>
public sealed class MailEventLogic(VoxaContext context, IOptions<MailOptions> options) : IMailEventLogic
{
    /// <summary>The name of the <c>v:</c> variable that carries <see cref="Voter.MailReference"/>.</summary>
    public const string ReferenceVariable = "voxa-mail";

    public const int ErrorLength = 300;

    public async Task HandleMailgunAsync(MailgunWebhookRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!IsSigned(request.Signature, options.Value.Mailgun.WebhookSigningKey))
        {
            throw new DomainForbiddenException(Texts.Get("Error.WebhookSignature"));
        }

        var data = request.EventData;
        if (data is null || Reference(data) is not { } reference || Outcome(data) is not { } outcome)
        {
            return;
        }

        var (delivery, error) = outcome;
        var voters = await context.Voters.Where(v => v.MailReference == reference).ToListAsync(cancellationToken);
        var changed = false;
        foreach (var voter in voters.Where(v => Rank(delivery) > Rank(v.MailDelivery)))
        {
            voter.MailDelivery = delivery;
            voter.MailError = error;
            changed = true;
        }

        if (changed)
        {
            _ = await context.SaveChangesAsync(cancellationToken);
        }
    }

    /// <summary>
    /// Mailgun signs each webhook with HMAC-SHA256 over timestamp and token, keyed with the webhook signing key. A
    /// replayed genuine event is harmless: states only move forward, and a mail sent again has a new reference.
    /// </summary>
    internal static bool IsSigned(MailgunSignature? signature, string? key)
    {
        if (string.IsNullOrWhiteSpace(key) || signature is not { Timestamp: { Length: > 0 } timestamp, Token: { Length: > 0 } token, Signature: { Length: > 0 } given })
        {
            return false;
        }

        var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(key.Trim()), Encoding.UTF8.GetBytes(timestamp + token));
        byte[] actual;
        try
        {
            actual = Convert.FromHexString(given);
        }
        catch (FormatException)
        {
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(expected, actual);
    }

    private static Guid? Reference(MailgunEventData data) =>
        data.UserVariables?.GetValueOrDefault(ReferenceVariable) is { ValueKind: JsonValueKind.String } value && Guid.TryParse(value.GetString(), out var reference)
            ? reference
            : null;

    /// <summary>What an event means for the mail; null for events that say nothing about delivery (opens, clicks, complaints).</summary>
    private static (MailDelivery Delivery, string? Error)? Outcome(MailgunEventData data) => data.Event?.ToUpperInvariant() switch
    {
        "DELIVERED" => (MailDelivery.Delivered, null),
        "FAILED" when string.Equals(data.Severity, "temporary", StringComparison.OrdinalIgnoreCase) => (MailDelivery.Deferred, null),
        "FAILED" => (MailDelivery.Failed, Shorten(data.DeliveryStatus?.Description ?? data.DeliveryStatus?.Message ?? data.Reason)),
        "REJECTED" => (MailDelivery.Failed, Shorten(data.Reject?.Description ?? data.Reject?.Reason)),
        _ => null,
    };

    /// <summary>
    /// States only move forward, so events may come twice or out of order. Delivered and Failed are both final: the
    /// first one to arrive stays.
    /// </summary>
    private static int Rank(MailDelivery delivery) => delivery switch
    {
        MailDelivery.None => 0,
        MailDelivery.Sent => 1,
        MailDelivery.Deferred => 2,
        MailDelivery.Delivered or MailDelivery.Failed => 3,
        _ => 0,
    };

    private static string? Shorten(string? text)
    {
        var clean = Mapping.Clean(text);
        return clean is null || clean.Length <= ErrorLength ? clean : clean[..(ErrorLength - 1)] + "…";
    }
}
