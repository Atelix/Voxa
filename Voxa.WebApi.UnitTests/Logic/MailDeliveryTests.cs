using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Voxa.Abstractions;
using Voxa.Abstractions.Models;
using Voxa.Abstractions.Services;
using Voxa.Logic;
using Voxa.Persistence.Entity;
using Voxa.Services;

namespace Voxa.WebApi.UnitTests.Logic;

/// <summary>Mailgun's delivery events tell the board whether each code mail arrived, without linking a code to a member.</summary>
public sealed class MailDeliveryTests : IDisposable
{
    private static readonly DateTime s_meetingStart = new(2027, 2, 2, 17, 45, 0, DateTimeKind.Utc);
    private readonly TestServices _services = new(new DateTimeOffset(2027, 2, 1, 9, 0, 0, TimeSpan.Zero));

    public MailDeliveryTests() => _services.Mail.AsProvider = true;

    public void Dispose() => _services.Dispose();

    [Fact]
    public async Task TheTestMailboxCountsAsDeliveredAtOnce()
    {
        _services.Mail.AsProvider = false;
        var meetingId = await SendCodesAsync();

        var list = await _services.Voters.ListAsync(meetingId, CancellationToken.None);

        Assert.All(list.Voters.Where(static v => v.Email is not null), static v => Assert.Equal(MailDelivery.Delivered, v.MailDelivery));
    }

    [Fact]
    public async Task ADeliveredEventMarksTheMailDeliveredAndRepeatsChangeNothing()
    {
        var meetingId = await SendCodesAsync();
        var reference = ReferenceOf("los@example.org");
        Assert.Equal(MailDelivery.Sent, (await VoterAsync(meetingId, "Los Lid")).MailDelivery);

        await _services.MailEvents.HandleMailgunAsync(Signed("delivered", reference), CancellationToken.None);
        await _services.MailEvents.HandleMailgunAsync(Signed("delivered", reference), CancellationToken.None);
        // A late temporary failure (sent before the delivery) does not undo it.
        await _services.MailEvents.HandleMailgunAsync(Signed("failed", reference, severity: "temporary"), CancellationToken.None);

        var voter = await VoterAsync(meetingId, "Los Lid");
        Assert.Equal(MailDelivery.Delivered, voter.MailDelivery);
        Assert.Null(voter.MailError);
        Assert.Equal(MailDelivery.Sent, (await VoterAsync(meetingId, "Ouder Lid")).MailDelivery);
    }

    [Fact]
    public async Task ATemporaryFailureIsDeferredUntilTheMailArrives()
    {
        var meetingId = await SendCodesAsync();
        var reference = ReferenceOf("los@example.org");

        await _services.MailEvents.HandleMailgunAsync(Signed("failed", reference, severity: "temporary"), CancellationToken.None);
        Assert.Equal(MailDelivery.Deferred, (await VoterAsync(meetingId, "Los Lid")).MailDelivery);
        await _services.MailEvents.HandleMailgunAsync(Signed("delivered", reference), CancellationToken.None);
        Assert.Equal(MailDelivery.Delivered, (await VoterAsync(meetingId, "Los Lid")).MailDelivery);
    }

    [Fact]
    public async Task APermanentFailureMarksEveryVoterOfThatMailWithTheReason()
    {
        var meetingId = await SendCodesAsync();

        await _services.MailEvents.HandleMailgunAsync(Signed("failed", ReferenceOf("ouder@example.org"), severity: "permanent", description: "550 5.1.1 No such user"), CancellationToken.None);

        var list = await _services.Voters.ListAsync(meetingId, CancellationToken.None);
        var family = list.Voters.Where(static v => v.Email == "ouder@example.org").ToList();
        Assert.Equal(3, family.Count);
        Assert.All(family, static v => Assert.Equal(MailDelivery.Failed, v.MailDelivery));
        Assert.All(family, static v => Assert.Equal("550 5.1.1 No such user", v.MailError));
        Assert.Equal(3, list.Undelivered);
        Assert.Equal(MailDelivery.Sent, list.Voters.Single(static v => v.Name == "Los Lid").MailDelivery);
    }

    [Fact]
    public async Task ARejectedMailFails()
    {
        var meetingId = await SendCodesAsync();

        await _services.MailEvents.HandleMailgunAsync(Signed("rejected", ReferenceOf("los@example.org")), CancellationToken.None);

        Assert.Equal(MailDelivery.Failed, (await VoterAsync(meetingId, "Los Lid")).MailDelivery);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("0123456789abcdef")]
    [InlineData("not hex at all")]
    public async Task AWrongSignatureIsRefusedAndChangesNothing(string? signature)
    {
        var meetingId = await SendCodesAsync();
        var signed = Signed("failed", ReferenceOf("los@example.org"), severity: "permanent");
        var forged = new MailgunWebhookRequest
        {
            Signature = new MailgunSignature { Timestamp = signed.Signature!.Timestamp, Token = signed.Signature.Token, Signature = signature },
            EventData = signed.EventData,
        };

        _ = await Assert.ThrowsAsync<DomainForbiddenException>(() => _services.MailEvents.HandleMailgunAsync(forged, CancellationToken.None));
        Assert.Equal(MailDelivery.Sent, (await VoterAsync(meetingId, "Los Lid")).MailDelivery);
    }

    [Fact]
    public async Task WithoutASigningKeyEveryEventIsRefused()
    {
        var logic = new MailEventLogic(_services.Context, Options.Create(new MailOptions { Mode = "Mailgun" }));

        _ = await Assert.ThrowsAsync<DomainForbiddenException>(() => logic.HandleMailgunAsync(Signed("delivered", Guid.NewGuid()), CancellationToken.None));
    }

    [Fact]
    public async Task EventsForUnknownMailsAndOtherEventsAreIgnored()
    {
        var meetingId = await SendCodesAsync();
        var reference = ReferenceOf("los@example.org");

        await _services.MailEvents.HandleMailgunAsync(Signed("delivered", Guid.NewGuid()), CancellationToken.None);
        await _services.MailEvents.HandleMailgunAsync(Signed("opened", reference), CancellationToken.None);
        await _services.MailEvents.HandleMailgunAsync(Signed("delivered", null), CancellationToken.None);

        Assert.Equal(MailDelivery.Sent, (await VoterAsync(meetingId, "Los Lid")).MailDelivery);
    }

    [Fact]
    public async Task AFailedMailIsResetForEveryoneInItToACorrectedAddress()
    {
        var meetingId = await SendCodesAsync();
        var oldReference = ReferenceOf("ouder@example.org");
        var oldCodes = TestServices.CodesIn(_services.Outbox.Messages().Single(static m => m.To == "ouder@example.org").Text);
        await _services.MailEvents.HandleMailgunAsync(Signed("failed", oldReference, severity: "permanent"), CancellationToken.None);
        var jeugd = await VoterAsync(meetingId, "Jeugd Een");
        var hashesBefore = await _services.Context.VotingCodes.CountAsync();

        var reset = await _services.Voters.ResetCodeAsync(jeugd.Id, new ResetCodeRequest { Method = CodeResetMethod.Mail, Email = "nieuw@example.org" }, CancellationToken.None);

        Assert.Equal(3, reset.Voters.Count);
        Assert.Null(reset.PaperCode);
        Assert.All(reset.Voters, static v => Assert.Equal(MailDelivery.Sent, v.MailDelivery));
        var mail = _services.Mail.Last!;
        Assert.Equal("nieuw@example.org", mail.To);
        var newCodes = TestServices.CodesIn(mail.Text);
        Assert.Equal(3, newCodes.Count);
        Assert.NotEqual(oldReference, mail.Reference);
        var list = await _services.Voters.ListAsync(meetingId, CancellationToken.None);
        Assert.All(list.Voters.Where(static v => v.Name is "Ouder Lid" or "Jeugd Een" or "Jeugd Twee"), static v => Assert.Equal("nieuw@example.org", v.Email));
        Assert.Equal(0, list.Undelivered);
        Assert.Equal(3, list.CodesReset);
        var meeting = await _services.Meetings.GetAsync(meetingId, CancellationToken.None);
        Assert.Equal(4, meeting.CodesIssued);
        Assert.Equal(3, meeting.CodesReset);
        // No extra codes: the old hashes were replaced, so the old codes no longer work and the new ones do.
        Assert.Equal(hashesBefore, await _services.Context.VotingCodes.CountAsync());
        foreach (var old in oldCodes)
        {
            _ = await Assert.ThrowsAsync<ObjectNotFoundException>(() => _services.Ballot.SessionAsync(new BallotCodeRequest { Code = old }, CancellationToken.None));
        }

        var session = await _services.Ballot.SessionAsync(new BallotCodeRequest { Code = newCodes[0] }, CancellationToken.None);
        Assert.Equal(meeting.Name, session.MeetingName);

        // A late event for the first mail no longer applies; the new one does.
        await _services.MailEvents.HandleMailgunAsync(Signed("failed", oldReference, severity: "permanent"), CancellationToken.None);
        Assert.Equal(MailDelivery.Sent, (await VoterAsync(meetingId, "Jeugd Een")).MailDelivery);
        await _services.MailEvents.HandleMailgunAsync(Signed("delivered", mail.Reference), CancellationToken.None);
        Assert.Equal(MailDelivery.Delivered, (await VoterAsync(meetingId, "Jeugd Een")).MailDelivery);
    }

    [Fact]
    public async Task AResetOfOneMemberAtASharedAddressReplacesOnlyTheirCodeAndKeepsTheirVotes()
    {
        var meetingId = await SendCodesAsync();
        var family = TestServices.CodesIn(_services.Outbox.Messages().Single(static m => m.To == "ouder@example.org").Text);
        var item = (await _services.Meetings.GetAsync(meetingId, CancellationToken.None)).Items.Single();
        var forId = item.Options.Single(static o => o.Role == OptionRole.For).Id;
        foreach (var code in family)
        {
            await _services.Ballot.VoteAsync(new VoteRequest { Code = code, ItemId = item.Id, OptionIds = [forId] }, CancellationToken.None);
        }

        var jeugd = await VoterAsync(meetingId, "Jeugd Een");
        var reset = await _services.Voters.ResetCodeAsync(jeugd.Id, new ResetCodeRequest { Method = CodeResetMethod.Mail }, CancellationToken.None);

        Assert.Equal(jeugd.Id, Assert.Single(reset.Voters).Id);
        var newCode = Assert.Single(TestServices.CodesIn(_services.Mail.Last!.Text));
        Assert.Equal("ouder@example.org", _services.Mail.Last!.To);
        // The board sees that the member voted on the item, before and after the reset, but not how.
        Assert.Equal([item.Id], (await VoterAsync(meetingId, "Jeugd Een")).VotedItemIds);
        Assert.Empty((await VoterAsync(meetingId, "Los Lid")).VotedItemIds);
        // The member already voted on the item, and the new code knows it: no second vote.
        var session = await _services.Ballot.SessionAsync(new BallotCodeRequest { Code = newCode }, CancellationToken.None);
        Assert.Equal(BallotItemStatus.Voted, session.Items.Single().Status);
        // The other members at the address keep their codes; exactly one of the three old codes stopped working.
        var stillWorking = 0;
        foreach (var code in family)
        {
            try
            {
                _ = await _services.Ballot.SessionAsync(new BallotCodeRequest { Code = code }, CancellationToken.None);
                stillWorking++;
            }
            catch (ObjectNotFoundException)
            {
            }
        }

        Assert.Equal(2, stillWorking);
        Assert.Equal(1, (await _services.Voters.ListAsync(meetingId, CancellationToken.None)).CodesReset);
        // The result shows that a code was reset, so a reset cannot go unnoticed.
        _ = await _services.Agenda.CloseAsync(item.Id, CancellationToken.None);
        var result = await _services.Results.ResultAsync(item.Id, CancellationToken.None);
        Assert.Equal(1, result.CodesReset);
        Assert.Equal(3, result.Ballots.Total);
    }

    [Fact]
    public async Task APaperResetShowsTheNewCodeOnceAndStopsTheOldOne()
    {
        var meetingId = await SendCodesAsync();
        var oldCode = TestServices.CodesIn(_services.Outbox.Messages().Single(static m => m.To == "los@example.org").Text).Single();
        var voter = await VoterAsync(meetingId, "Los Lid");
        var mails = _services.Outbox.Messages().Count;

        var reset = await _services.Voters.ResetCodeAsync(voter.Id, new ResetCodeRequest { Method = CodeResetMethod.Paper }, CancellationToken.None);

        Assert.NotNull(reset.PaperCode);
        Assert.Equal(mails, _services.Outbox.Messages().Count);
        Assert.Equal(MailDelivery.None, Assert.Single(reset.Voters).MailDelivery);
        _ = await Assert.ThrowsAsync<ObjectNotFoundException>(() => _services.Ballot.SessionAsync(new BallotCodeRequest { Code = oldCode }, CancellationToken.None));
        _ = await _services.Ballot.SessionAsync(new BallotCodeRequest { Code = reset.PaperCode }, CancellationToken.None);
        Assert.DoesNotContain(reset.PaperCode.Replace("-", string.Empty, StringComparison.Ordinal), await _services.Context.VotingCodes.Select(static c => c.Hash).ToListAsync());
    }

    [Fact]
    public async Task AMemberWithoutACodeCannotBeReset()
    {
        var meetingId = await SendCodesAsync();
        var voter = await VoterAsync(meetingId, "Papier Lid");

        _ = await Assert.ThrowsAsync<DomainConflictException>(() => _services.Voters.ResetCodeAsync(voter.Id, new ResetCodeRequest { Method = CodeResetMethod.Paper }, CancellationToken.None));
    }

    [Fact]
    public async Task ARefusedResetMailChangesNothing()
    {
        var meetingId = await SendCodesAsync();
        var oldCode = TestServices.CodesIn(_services.Outbox.Messages().Single(static m => m.To == "los@example.org").Text).Single();
        await _services.MailEvents.HandleMailgunAsync(Signed("failed", ReferenceOf("los@example.org"), severity: "permanent"), CancellationToken.None);
        var voter = await VoterAsync(meetingId, "Los Lid");
        _services.Mail.Refuse = true;

        _ = await Assert.ThrowsAsync<DomainValidationException>(() => _services.Voters.ResetCodeAsync(voter.Id, new ResetCodeRequest { Method = CodeResetMethod.Mail, Email = "ander@example.org" }, CancellationToken.None));

        var after = await VoterAsync(meetingId, "Los Lid");
        Assert.Equal(MailDelivery.Failed, after.MailDelivery);
        Assert.Equal("los@example.org", after.Email);
        _ = await _services.Ballot.SessionAsync(new BallotCodeRequest { Code = oldCode }, CancellationToken.None);
        Assert.Equal(0, (await _services.Voters.ListAsync(meetingId, CancellationToken.None)).CodesReset);
    }

    [Fact]
    public async Task ArchivingDeletesTheDeliveryStatusWithTheVoters()
    {
        var meetingId = await SendCodesAsync();
        var reference = ReferenceOf("los@example.org");

        _ = await _services.Meetings.ArchiveAsync(meetingId, CancellationToken.None);
        await _services.MailEvents.HandleMailgunAsync(Signed("delivered", reference), CancellationToken.None);

        Assert.Empty(await _services.Context.Voters.ToListAsync());
    }

    [Fact]
    public async Task TheReferenceNamesTheMailAndNotTheCode()
    {
        _ = await SendCodesAsync();
        var mail = _services.Outbox.Messages().Single(static m => m.To == "los@example.org");
        var reference = ReferenceOf("los@example.org");
        var code = TestServices.CodesIn(mail.Text).Single();

        Assert.DoesNotContain(reference.ToString("N"), mail.Text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(await _services.Context.VotingCodes.Select(static c => c.Id).ToListAsync(), id => id == reference);
        Assert.DoesNotContain(await _services.Context.VotingCodes.Select(static c => c.Hash).ToListAsync(), h => h.Contains(reference.ToString("N"), StringComparison.OrdinalIgnoreCase));
        Assert.NotEmpty(code);
    }

    [Fact]
    public async Task MailgunGetsTheReferenceAsAVariable()
    {
        using var handler = new CapturingHandler();
        using var http = new HttpClient(handler);
        var sender = new MailgunMailSender(http, Options.Create(new MailOptions { Mode = "Mailgun", Mailgun = new MailgunOptions { Domain = "mg.example.org", ApiKey = "key" } }), NullLogger<MailgunMailSender>.Instance);
        var reference = Guid.NewGuid();

        Assert.True(await sender.SendAsync(new OutgoingMail("Club <noreply@example.org>", null, "lid@example.org", "Code", "text", "<p>html</p>", reference), CancellationToken.None));

        Assert.Contains("v%3Avoxa-mail=" + reference.ToString("N"), handler.Body, StringComparison.Ordinal);
        Assert.Contains("o%3Atracking-opens=no", handler.Body, StringComparison.Ordinal);
    }

    private static MailgunWebhookRequest Signed(string eventName, Guid? reference, string? severity = null, string? description = null)
    {
        const string timestamp = "1798797600";
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(25));
        var signature = Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(TestServices.WebhookKey), Encoding.UTF8.GetBytes(timestamp + token)));
        var variables = reference is { } r
            ? new Dictionary<string, JsonElement> { [MailEventLogic.ReferenceVariable] = JsonSerializer.SerializeToElement(r.ToString("N")) }
            : [];
        return new MailgunWebhookRequest
        {
            Signature = new MailgunSignature { Timestamp = timestamp, Token = token, Signature = signature },
            EventData = new MailgunEventData
            {
                Event = eventName,
                Severity = severity,
                UserVariables = variables,
                DeliveryStatus = description is null ? null : new MailgunDeliveryStatus { Description = description },
            },
        };
    }

    private Guid ReferenceOf(string email) =>
        _services.Context.Voters.AsNoTracking().First(v => v.Email == email).MailReference!.Value;

    private async Task<VoterModel> VoterAsync(Guid meetingId, string name) =>
        (await _services.Voters.ListAsync(meetingId, CancellationToken.None)).Voters.Single(v => v.Name == name);

    private async Task<Guid> SendCodesAsync()
    {
        var meeting = await _services.Meetings.CreateAsync(new MeetingRequest { Name = "ALV 2027", StartsAt = s_meetingStart, AdvanceVoting = true, AdvanceOpensAt = s_meetingStart.AddDays(-10) }, CancellationToken.None);
        _ = await _services.Agenda.AddAsync(meeting.Id, new AgendaItemRequest { Title = "Begroting 2027" }, CancellationToken.None);
        const string csv = "naam;email;geboortedatum;ouder naam;ouder email\n"
                         + "Ouder Lid;ouder@example.org;1980-01-01;;\n"
                         + "Jeugd Een;;2014-03-03;Ouder Lid;ouder@example.org\n"
                         + "Jeugd Twee;;2016-04-04;Ouder Lid;ouder@example.org\n"
                         + "Los Lid;los@example.org;1990-01-01;;\n"
                         + "Papier Lid;;1990-01-01;;";
        _ = await _services.Voters.ImportAsync(meeting.Id, new VoterImportRequest { Csv = csv }, CancellationToken.None);
        var settings = ClubSettingsStore.Defaults();
        settings.MailFromAddress = "noreply@example.org";
        _ = _services.Context.ClubSettings.Add(settings);
        _ = await _services.Context.SaveChangesAsync();
        var sent = await _services.Voters.SendCodesAsync(meeting.Id, CancellationToken.None);
        Assert.Equal(4, sent.Sent);
        return meeting.Id;
    }

    private sealed class CapturingHandler : HttpMessageHandler
    {
        public string Body { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK);
        }
    }
}
