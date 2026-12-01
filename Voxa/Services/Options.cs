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

public sealed class AppOptions
{
    public const string Section = "App";

    /// <summary>The voting page's address, used in mails, for example https://alv.sittardcondors.nl.</summary>
    public string PublicUrl { get; set; } = "http://localhost:3000";
}

public sealed class AdminOptions
{
    public const string Section = "Admin";

    /// <summary>The board's shared password. Required outside Development.</summary>
    public string? Password { get; set; }
}

public sealed class CodeOptions
{
    public const string Section = "Codes";

    /// <summary>
    /// The secret key of the code hash. Without it a stolen database cannot be used to try every possible code
    /// offline. Required outside Development.
    /// </summary>
    public string? Pepper { get; set; }
}

/// <summary>Where the API keeps files. Production mounts a volume there (docker-compose-production.yml).</summary>
public sealed class StorageOptions
{
    public const string Section = "Storage";

    /// <summary>The folder for stored files; a relative path is relative to the API's working directory.</summary>
    public string Path { get; set; } = "data";
}
