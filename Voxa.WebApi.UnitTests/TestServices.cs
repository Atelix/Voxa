using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Voxa.Abstractions.Services;
using Voxa.Logic;
using Voxa.Services;

namespace Voxa.WebApi.UnitTests;

/// <summary>A fixed client for the rate limiter.</summary>
internal sealed class TestClient : IClientIdentity
{
    public string Address { get; set; } = "192.0.2.1";

    public string Network { get; set; } = "192.0.2.1";
}

/// <summary>
/// Puts mail in the test mailbox. With <see cref="AsProvider"/> it acts like Mailgun (not a trial, so deliveries wait
/// for events), and with <see cref="Refuse"/> the provider refuses every mail. <see cref="Last"/> is the last mail.
/// </summary>
internal sealed class SwitchableMailSender(OutboxMailSender outbox) : IMailSender
{
    public bool AsProvider { get; set; }

    public bool Refuse { get; set; }

    public OutgoingMail? Last { get; private set; }

    public bool IsTrial => !AsProvider;

    public async Task<bool> SendAsync(OutgoingMail mail, CancellationToken cancellationToken)
    {
        if (Refuse)
        {
            return false;
        }

        Last = mail;
        return await outbox.SendAsync(mail, cancellationToken);
    }
}

/// <summary>Every logic class on one in-memory database, with mail in the test mailbox and a fake clock.</summary>
internal sealed class TestServices : IDisposable
{
    public TestServices(DateTimeOffset now)
    {
        Time = new FakeTimeProvider(now);
        Context = TestDatabase.Create();
        Club = new ClubSettingsStore(Context);
        Logos = new FileLogoStore(Options.Create(new StorageOptions { Path = StoragePath }));
        Codes = new CodeService(Options.Create(new CodeOptions { Pepper = "test-pepper" }));
        Outbox = new OutboxMailSender(Time);
        Mail = new SwitchableMailSender(Outbox);
        Limiter = new AttemptLimiter(Time);
        Meetings = new MeetingLogic(Context, Club, Time);
        Agenda = new AgendaLogic(Context);
        Results = new ResultLogic(Context, Time);
        Voters = new VoterLogic(Context, Club, Codes, Mail, Options.Create(new AppOptions { PublicUrl = "https://stem.example.org" }), MailSettings);
        MailEvents = new MailEventLogic(Context, MailSettings);
        Ballot = new BallotLogic(Context, Codes, Limiter, Client, Time);
    }

    public FakeTimeProvider Time { get; }

    public VoxaContext Context { get; }

    public ClubSettingsStore Club { get; }

    public CodeService Codes { get; }

    public OutboxMailSender Outbox { get; }

    /// <summary>The mail sender the logic uses: the test mailbox, or a stand-in for Mailgun.</summary>
    public SwitchableMailSender Mail { get; }

    public const string WebhookKey = "test-webhook-signing-key";

    public IOptions<MailOptions> MailSettings { get; } = Options.Create(new MailOptions { Mode = "Mailgun", Mailgun = new MailgunOptions { WebhookSigningKey = WebhookKey } });

    public MailEventLogic MailEvents { get; }

    public AttemptLimiter Limiter { get; }

    public TestClient Client { get; } = new();

    public MeetingLogic Meetings { get; }

    public AgendaLogic Agenda { get; }

    public ResultLogic Results { get; }

    public VoterLogic Voters { get; }

    public BallotLogic Ballot { get; }

    /// <summary>The codes in the test mailbox, read from the mails as a member would.</summary>
    public IReadOnlyList<string> MailedCodes() => [.. Outbox.Messages().SelectMany(static m => CodesIn(m.Text))];

    /// <summary>The codes in one mail: "Jouw stemcode: ..." or, for an address with several voters, "Stemcode voor ...: ...".</summary>
    public static IReadOnlyList<string> CodesIn(string text) =>
        [.. System.Text.RegularExpressions.Regex.Matches(text, @"^(?:Jouw stemcode|Stemcode voor .+): (\S+)$", System.Text.RegularExpressions.RegexOptions.Multiline).Select(static m => m.Groups[1].Value)];

    /// <summary>A folder of this test's own for stored files, removed afterwards.</summary>
    public string StoragePath { get; } = Path.Combine(Path.GetTempPath(), "voxa-test-" + Guid.NewGuid().ToString("N"));

    public FileLogoStore Logos { get; }

    public void Dispose()
    {
        Context.Dispose();
        if (Directory.Exists(StoragePath))
        {
            Directory.Delete(StoragePath, recursive: true);
        }
    }
}
