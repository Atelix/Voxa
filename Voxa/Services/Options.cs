namespace Voxa.Services;

/// <summary>How mail leaves the server. The sender name and address are club settings.</summary>
public sealed class MailOptions
{
    public const string Section = "Mail";

    /// <summary><c>Outbox</c> (trial: mail stays in memory and never leaves the server) or <c>Mailgun</c>.</summary>
    public string Mode { get; set; } = "Outbox";

    /// <summary>When set, every mail goes to this address instead of the voter: for a trial with real mail.</summary>
    public string? RedirectTo { get; set; }

    public MailgunOptions Mailgun { get; set; } = new();

    public bool IsMailgun => string.Equals(Mode, "Mailgun", StringComparison.OrdinalIgnoreCase);

    /// <summary>Whether <see cref="Mode"/> is one of the two modes.</summary>
    public bool IsKnownMode => IsMailgun || string.Equals(Mode, "Outbox", StringComparison.OrdinalIgnoreCase);

    /// <summary>True when the board can see whether code mails arrived: the test mailbox, or Mailgun with webhooks.</summary>
    public bool TracksDelivery => !IsMailgun || !string.IsNullOrWhiteSpace(Mailgun.WebhookSigningKey);
}

public sealed class MailgunOptions
{
    public string BaseUrl { get; set; } = "https://api.eu.mailgun.net/v3/";

    public string? Domain { get; set; }

    public string? ApiKey { get; set; }

    /// <summary>
    /// The HTTP webhook signing key (Mailgun: Sending, Webhooks). With it Voxa accepts delivery events at
    /// <c>/api/mail/mailgun</c>; without it every event is refused and the board sees no delivery status.
    /// </summary>
    public string? WebhookSigningKey { get; set; }
}

/// <summary>
/// The key a member administration (or an automation such as n8n) sends as <c>Authorization: Bearer</c> to push the
/// member list to the import API. One installation serves one club, so this is the club's key. Not set: the import
/// API refuses every request.
/// </summary>
public sealed class ImportOptions
{
    public const string Section = "Import";

    /// <summary>Keys shorter than this are refused at start-up; generate one with <c>openssl rand -hex 32</c>.</summary>
    public const int MinKeyLength = 32;

    public string? ApiKey { get; set; }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ApiKey);
}

public sealed class AppOptions
{
    public const string Section = "App";

    /// <summary>The voting page's address, used in mails, for example https://stem.sittardcondors.nl.</summary>
    public string PublicUrl { get; set; } = "http://localhost:3000";
}
