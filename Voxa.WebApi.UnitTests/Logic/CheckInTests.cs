using Microsoft.EntityFrameworkCore;
using Voxa.Abstractions;
using Voxa.Abstractions.Models;
using Voxa.Persistence.Entity;

namespace Voxa.WebApi.UnitTests.Logic;

/// <summary>Signing members in at the door sends codes only to the members who came, from the full member list.</summary>
public sealed class CheckInTests : IDisposable
{
    private static readonly DateTime s_meetingStart = new(2027, 2, 2, 17, 45, 0, DateTimeKind.Utc);
    private readonly TestServices _services = new(new DateTimeOffset(2027, 2, 2, 17, 30, 0, TimeSpan.Zero));

    public void Dispose() => _services.Dispose();

    [Fact]
    public async Task SigningInMailsACodeToThatMemberOnly()
    {
        var meetingId = await ImportAsync();
        var voter = await VoterAsync(meetingId, "Los Lid");

        var result = await _services.Voters.CheckInAsync(voter.Id, new CheckInRequest { Method = CodeResetMethod.Mail }, CancellationToken.None);

        Assert.True(result.CodeIssued);
        Assert.Null(result.PaperCode);
        Assert.True(result.Voter.CheckedIn);
        Assert.True(result.Voter.CodeSent);
        var mail = Assert.Single(_services.Outbox.Messages());
        Assert.Equal("los@example.org", mail.To);
        var code = Assert.Single(TestServices.CodesIn(mail.Text));
        _ = await _services.Ballot.SessionAsync(new BallotCodeRequest { Code = code }, CancellationToken.None);

        var list = await _services.Voters.ListAsync(meetingId, CancellationToken.None);
        Assert.Equal(1, list.CheckedIn);
        Assert.Equal(1, list.CodesSent);
        Assert.Equal(4, list.Voters.Count(static v => !v.CheckedIn && !v.CodeSent));
        var meeting = await _services.Context.Meetings.SingleAsync(m => m.Id == meetingId);
        Assert.Equal(1, meeting.CodesIssued);
        Assert.Equal(MeetingStatus.Ready, meeting.Status);
    }

    [Fact]
    public async Task AMemberWhoSharesAnAddressGetsOnlyTheirOwnCode()
    {
        var meetingId = await ImportAsync();
        var voter = await VoterAsync(meetingId, "Jeugd Een");

        _ = await _services.Voters.CheckInAsync(voter.Id, new CheckInRequest { Method = CodeResetMethod.Mail }, CancellationToken.None);

        var mail = Assert.Single(_services.Outbox.Messages());
        Assert.Equal("ouder@example.org", mail.To);
        _ = Assert.Single(_services.MailedCodes());
        Assert.False((await VoterAsync(meetingId, "Ouder Lid")).CodeSent);
    }

    [Fact]
    public async Task OnPaperTheCodeIsShownOnceAndNoMailIsSent()
    {
        var meetingId = await ImportAsync();
        var voter = await VoterAsync(meetingId, "Papier Lid");

        var result = await _services.Voters.CheckInAsync(voter.Id, new CheckInRequest { Method = CodeResetMethod.Paper }, CancellationToken.None);

        Assert.NotNull(result.PaperCode);
        Assert.Empty(_services.Outbox.Messages());
        _ = await _services.Ballot.SessionAsync(new BallotCodeRequest { Code = result.PaperCode }, CancellationToken.None);
        Assert.DoesNotContain(result.PaperCode.Replace("-", string.Empty, StringComparison.Ordinal), await _services.Context.VotingCodes.Select(static c => c.Hash).ToListAsync());
    }

    [Fact]
    public async Task SigningInTwiceOrAfterTheCodesWentOutIssuesNoSecondCode()
    {
        var meetingId = await ImportAsync();
        var voter = await VoterAsync(meetingId, "Los Lid");
        _ = await _services.Voters.CheckInAsync(voter.Id, new CheckInRequest { Method = CodeResetMethod.Mail }, CancellationToken.None);

        var again = await _services.Voters.CheckInAsync(voter.Id, new CheckInRequest { Method = CodeResetMethod.Paper }, CancellationToken.None);

        Assert.False(again.CodeIssued);
        Assert.Null(again.PaperCode);
        Assert.True(again.Voter.CheckedIn);
        _ = Assert.Single(_services.Outbox.Messages());
        Assert.Equal(1, (await _services.Context.Meetings.SingleAsync(m => m.Id == meetingId)).CodesIssued);
    }

    [Fact]
    public async Task AMemberWithoutAnAddressNeedsOneOrPaper()
    {
        var meetingId = await ImportAsync();
        var voter = await VoterAsync(meetingId, "Papier Lid");

        _ = await Assert.ThrowsAsync<DomainValidationException>(() => _services.Voters.CheckInAsync(voter.Id, new CheckInRequest { Method = CodeResetMethod.Mail }, CancellationToken.None));
        Assert.False((await VoterAsync(meetingId, "Papier Lid")).CheckedIn);

        var result = await _services.Voters.CheckInAsync(voter.Id, new CheckInRequest { Method = CodeResetMethod.Mail, Email = "nieuw@example.org" }, CancellationToken.None);

        Assert.Equal("nieuw@example.org", result.Voter.Email);
        Assert.Equal("nieuw@example.org", Assert.Single(_services.Outbox.Messages()).To);
    }

    [Fact]
    public async Task ARefusedMailLeavesTheMemberSignedOutWithoutACode()
    {
        var meetingId = await ImportAsync();
        var voter = await VoterAsync(meetingId, "Los Lid");
        _services.Mail.Refuse = true;

        _ = await Assert.ThrowsAsync<DomainValidationException>(() => _services.Voters.CheckInAsync(voter.Id, new CheckInRequest { Method = CodeResetMethod.Mail }, CancellationToken.None));

        var after = await VoterAsync(meetingId, "Los Lid");
        Assert.False(after.CheckedIn);
        Assert.False(after.CodeSent);
        Assert.Empty(await _services.Context.VotingCodes.ToListAsync());
    }

    private async Task<VoterModel> VoterAsync(Guid meetingId, string name) =>
        (await _services.Voters.ListAsync(meetingId, CancellationToken.None)).Voters.Single(v => v.Name == name);

    private async Task<Guid> ImportAsync()
    {
        var meeting = await _services.Meetings.CreateAsync(new MeetingRequest { Name = "ALV 2027", StartsAt = s_meetingStart }, CancellationToken.None);
        _ = await _services.Agenda.AddAsync(meeting.Id, new AgendaItemRequest { Title = "Begroting 2027" }, CancellationToken.None);
        const string csv = "naam;email;geboortedatum;ouder naam;ouder email\n"
                         + "Ouder Lid;ouder@example.org;1980-01-01;;\n"
                         + "Jeugd Een;;2014-03-03;Ouder Lid;ouder@example.org\n"
                         + "Jeugd Twee;;2016-04-04;Ouder Lid;ouder@example.org\n"
                         + "Los Lid;los@example.org;1990-01-01;;\n"
                         + "Papier Lid;;1990-01-01;;";
        _ = await _services.Voters.ImportAsync(meeting.Id, new VoterImportRequest { Csv = csv }, CancellationToken.None);
        return meeting.Id;
    }
}
