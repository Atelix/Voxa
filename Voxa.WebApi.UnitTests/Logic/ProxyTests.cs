using Microsoft.EntityFrameworkCore;
using Voxa.Abstractions;
using Voxa.Abstractions.Models;

namespace Voxa.WebApi.UnitTests.Logic;

/// <summary>
/// A member hands their vote to another member by a written proxy (volmacht) that the board records: the holder gets
/// the member's code with their own, and the member cannot vote while the proxy stands.
/// </summary>
public sealed class ProxyTests : IDisposable
{
    private static readonly DateTime s_meetingStart = new(2027, 2, 2, 17, 45, 0, DateTimeKind.Utc);
    private readonly TestServices _services = new(new DateTimeOffset(2027, 1, 20, 12, 0, 0, TimeSpan.Zero));

    public void Dispose() => _services.Dispose();

    [Fact]
    public async Task TheHolderGetsTheMembersCodeInTheirOwnMail()
    {
        var meetingId = await ImportAsync();
        var anna = await VoterAsync(meetingId, "Anna");
        var bert = await VoterAsync(meetingId, "Bert");

        var result = await SetProxyAsync(anna.Id, bert.Id);
        _ = await _services.Voters.SendCodesAsync(meetingId, CancellationToken.None);

        Assert.Equal(bert.Id, result.Voter.ProxyHolderId);
        Assert.Null(result.PaperCode);
        var mails = _services.Outbox.Messages();
        Assert.DoesNotContain(mails, static m => m.To == "anna@example.org");
        var toBert = Assert.Single(mails, static m => m.To == "bert@example.org");
        Assert.StartsWith("Hoi Bert,", toBert.Text, StringComparison.Ordinal);
        Assert.Contains("Stemcode voor Anna (volmacht): ", toBert.Text, StringComparison.Ordinal);
        Assert.Equal(2, TestServices.CodesIn(toBert.Text).Count);
        var list = await _services.Voters.ListAsync(meetingId, CancellationToken.None);
        Assert.Equal(1, list.Proxies);
        Assert.Equal(1, list.ProxyMaxPerHolder);
        Assert.True(list.Voters.Single(static v => v.Name == "Anna").CodeSent);
    }

    [Fact]
    public async Task ACodeThatWentOutMovesToTheHolderAndTheOldOneStopsWorking()
    {
        var meetingId = await ImportAsync();
        _ = await _services.Voters.SendCodesAsync(meetingId, CancellationToken.None);
        var annaCode = Assert.Single(TestServices.CodesIn(Assert.Single(_services.Outbox.Messages(), static m => m.To == "anna@example.org").Text));
        var anna = await VoterAsync(meetingId, "Anna");
        var bert = await VoterAsync(meetingId, "Bert");

        _ = await SetProxyAsync(anna.Id, bert.Id);

        var moved = _services.Mail.Last!;
        Assert.Equal("bert@example.org", moved.To);
        Assert.Contains("Anna heeft je een volmacht gegeven", moved.Text, StringComparison.Ordinal);
        var bertCode = Assert.Single(TestServices.CodesIn(moved.Text));
        _ = await Assert.ThrowsAsync<ObjectNotFoundException>(() => _services.Ballot.SessionAsync(new BallotCodeRequest { Code = annaCode }, CancellationToken.None));
        _ = await _services.Ballot.SessionAsync(new BallotCodeRequest { Code = bertCode }, CancellationToken.None);
        Assert.Equal("anna@example.org", (await VoterAsync(meetingId, "Anna")).Email);
        Assert.Equal(1, (await _services.Context.Meetings.SingleAsync(m => m.Id == meetingId)).CodesReset);
    }

    [Fact]
    public async Task TakingTheProxyBackOnPaperGivesTheMemberANewCode()
    {
        var meetingId = await ImportAsync();
        var anna = await VoterAsync(meetingId, "Anna");
        var bert = await VoterAsync(meetingId, "Bert");
        _ = await SetProxyAsync(anna.Id, bert.Id);
        _ = await _services.Voters.SendCodesAsync(meetingId, CancellationToken.None);
        var codesForBert = TestServices.CodesIn(Assert.Single(_services.Outbox.Messages(), static m => m.To == "bert@example.org").Text);

        var back = await _services.Voters.SetProxyAsync(anna.Id, new ProxyRequest { HolderId = null, Method = CodeResetMethod.Paper }, CancellationToken.None);

        Assert.Null(back.Voter.ProxyHolderId);
        Assert.NotNull(back.PaperCode);
        _ = await _services.Ballot.SessionAsync(new BallotCodeRequest { Code = back.PaperCode }, CancellationToken.None);
        // One of Bert's two codes was Anna's and no longer works; his own still does.
        var working = 0;
        foreach (var code in codesForBert)
        {
            try
            {
                _ = await _services.Ballot.SessionAsync(new BallotCodeRequest { Code = code }, CancellationToken.None);
                working++;
            }
            catch (ObjectNotFoundException)
            {
            }
        }

        Assert.Equal(1, working);
    }

    [Fact]
    public async Task SigningInTheHolderIssuesTheMembersCodeToo()
    {
        var meetingId = await ImportAsync();
        var anna = await VoterAsync(meetingId, "Anna");
        var bert = await VoterAsync(meetingId, "Bert");
        _ = await SetProxyAsync(anna.Id, bert.Id);

        var paper = await _services.Voters.CheckInAsync(bert.Id, new CheckInRequest { Method = CodeResetMethod.Paper }, CancellationToken.None);

        Assert.NotNull(paper.PaperCode);
        var proxy = Assert.Single(paper.Proxies);
        Assert.Equal("Anna", proxy.Voter.Name);
        Assert.True(proxy.Voter.CodeSent);
        Assert.False(proxy.Voter.CheckedIn);
        _ = await _services.Ballot.SessionAsync(new BallotCodeRequest { Code = proxy.PaperCode! }, CancellationToken.None);
        Assert.Empty(_services.Outbox.Messages());
        Assert.Equal(2, (await _services.Context.Meetings.SingleAsync(m => m.Id == meetingId)).CodesIssued);
    }

    [Fact]
    public async Task SigningInTheHolderByMailSendsBothCodesInOneMail()
    {
        var meetingId = await ImportAsync();
        var anna = await VoterAsync(meetingId, "Anna");
        var bert = await VoterAsync(meetingId, "Bert");
        _ = await SetProxyAsync(anna.Id, bert.Id);

        var result = await _services.Voters.CheckInAsync(bert.Id, new CheckInRequest { Method = CodeResetMethod.Mail }, CancellationToken.None);

        Assert.Null(Assert.Single(result.Proxies).PaperCode);
        var mail = Assert.Single(_services.Outbox.Messages());
        Assert.Equal("bert@example.org", mail.To);
        Assert.Equal(2, TestServices.CodesIn(mail.Text).Count);
    }

    [Fact]
    public async Task AMemberWhoGaveAProxyCannotSignInThemselves()
    {
        var meetingId = await ImportAsync();
        var anna = await VoterAsync(meetingId, "Anna");
        var bert = await VoterAsync(meetingId, "Bert");
        _ = await SetProxyAsync(anna.Id, bert.Id);

        _ = await Assert.ThrowsAsync<DomainConflictException>(() => _services.Voters.CheckInAsync(anna.Id, new CheckInRequest { Method = CodeResetMethod.Paper }, CancellationToken.None));
        Assert.False((await VoterAsync(meetingId, "Anna")).CodeSent);
    }

    [Fact]
    public async Task TheStatutesLimitHowManyProxiesOneMemberHolds()
    {
        var meetingId = await ImportAsync();
        var anna = await VoterAsync(meetingId, "Anna");
        var bert = await VoterAsync(meetingId, "Bert");
        var cor = await VoterAsync(meetingId, "Cor");
        _ = await SetProxyAsync(anna.Id, bert.Id);

        _ = await Assert.ThrowsAsync<DomainValidationException>(() => SetProxyAsync(cor.Id, bert.Id));
        Assert.Null((await VoterAsync(meetingId, "Cor")).ProxyHolderId);
    }

    [Fact]
    public async Task AVoteIsNotPassedOnTwice()
    {
        var meetingId = await ImportAsync();
        var anna = await VoterAsync(meetingId, "Anna");
        var bert = await VoterAsync(meetingId, "Bert");
        var cor = await VoterAsync(meetingId, "Cor");
        _ = await SetProxyAsync(anna.Id, bert.Id);

        // Anna gave her vote away, so she cannot hold Cor's; Bert holds Anna's, so he cannot give his away.
        _ = await Assert.ThrowsAsync<DomainValidationException>(() => SetProxyAsync(cor.Id, anna.Id));
        _ = await Assert.ThrowsAsync<DomainValidationException>(() => SetProxyAsync(bert.Id, cor.Id));
        _ = await Assert.ThrowsAsync<DomainValidationException>(() => SetProxyAsync(cor.Id, cor.Id));
    }

    [Fact]
    public async Task ProxyVotingCanBeSwitchedOff()
    {
        var meetingId = await ImportAsync();
        var settings = await _services.Club.GetAsync(CancellationToken.None);
        settings.ProxyMaxPerHolder = 0;
        _ = _services.Context.ClubSettings.Add(settings);
        _ = await _services.Context.SaveChangesAsync();
        var anna = await VoterAsync(meetingId, "Anna");
        var bert = await VoterAsync(meetingId, "Bert");

        _ = await Assert.ThrowsAsync<DomainValidationException>(() => SetProxyAsync(anna.Id, bert.Id));
    }

    [Fact]
    public async Task RemovingTheHolderTakesTheProxyBack()
    {
        var meetingId = await ImportAsync();
        var anna = await VoterAsync(meetingId, "Anna");
        var bert = await VoterAsync(meetingId, "Bert");
        _ = await SetProxyAsync(anna.Id, bert.Id);

        await _services.Voters.DeleteAsync(bert.Id, CancellationToken.None);

        Assert.Null((await VoterAsync(meetingId, "Anna")).ProxyHolderId);
    }

    [Fact]
    public async Task AMemberWithAProxyWhoseHolderHasNoAddressGetsANamedPaperSlip()
    {
        var meetingId = await ImportAsync();
        var anna = await VoterAsync(meetingId, "Anna");
        var papier = await VoterAsync(meetingId, "Papier");
        _ = await SetProxyAsync(anna.Id, papier.Id);

        var sent = await _services.Voters.SendCodesAsync(meetingId, CancellationToken.None);
        var slips = await _services.Voters.CreatePaperCodesAsync(meetingId, new PaperCodesRequest { Count = 2 }, CancellationToken.None);

        Assert.Equal(2, sent.WithoutEmail);
        Assert.Contains(slips.Codes, static c => c.Name == "Anna (volmacht: Papier)");
        Assert.Contains(slips.Codes, static c => c.Name == "Papier");
    }

    private Task<ProxyResultModel> SetProxyAsync(Guid voterId, Guid holderId) =>
        _services.Voters.SetProxyAsync(voterId, new ProxyRequest { HolderId = holderId, Method = CodeResetMethod.Mail }, CancellationToken.None);

    private async Task<VoterModel> VoterAsync(Guid meetingId, string name) =>
        (await _services.Voters.ListAsync(meetingId, CancellationToken.None)).Voters.Single(v => v.Name == name);

    private async Task<Guid> ImportAsync()
    {
        var meeting = await _services.Meetings.CreateAsync(new MeetingRequest { Name = "ALV 2027", StartsAt = s_meetingStart }, CancellationToken.None);
        _ = await _services.Agenda.AddAsync(meeting.Id, new AgendaItemRequest { Title = "Begroting 2027" }, CancellationToken.None);
        const string csv = "naam;email\n"
                         + "Anna;anna@example.org\n"
                         + "Bert;bert@example.org\n"
                         + "Cor;cor@example.org\n"
                         + "Papier;";
        _ = await _services.Voters.ImportAsync(meeting.Id, new VoterImportRequest { Csv = csv }, CancellationToken.None);
        return meeting.Id;
    }
}
