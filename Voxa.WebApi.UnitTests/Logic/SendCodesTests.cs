using Voxa.Abstractions.Models;

namespace Voxa.WebApi.UnitTests.Logic;

/// <summary>Codes go out several mails at a time; every member still gets exactly one working code.</summary>
public sealed class SendCodesTests : IDisposable
{
    private static readonly DateTime s_meetingStart = new(2027, 2, 2, 17, 45, 0, DateTimeKind.Utc);
    private readonly TestServices _services = new(new DateTimeOffset(2027, 2, 1, 9, 0, 0, TimeSpan.Zero));

    public void Dispose() => _services.Dispose();

    [Fact]
    public async Task EveryMemberOfALargeListGetsOneWorkingCode()
    {
        const int members = 60;
        var meeting = await _services.Meetings.CreateAsync(new MeetingRequest { Name = "ALV 2027", StartsAt = s_meetingStart }, CancellationToken.None);
        _ = await _services.Agenda.AddAsync(meeting.Id, new AgendaItemRequest { Title = "Begroting 2027" }, CancellationToken.None);
        var csv = "naam;email\n" + string.Join('\n', Enumerable.Range(1, members).Select(static i => $"Lid {i:D2};lid{i}@example.org"));
        _ = await _services.Voters.ImportAsync(meeting.Id, new VoterImportRequest { Csv = csv }, CancellationToken.None);

        var sent = await _services.Voters.SendCodesAsync(meeting.Id, CancellationToken.None);

        Assert.Equal(members, sent.Sent);
        Assert.Equal(members, _services.Outbox.Messages().Select(static m => m.To).Distinct().Count());
        var codes = _services.MailedCodes();
        Assert.Equal(members, codes.Distinct().Count());
        var list = await _services.Voters.ListAsync(meeting.Id, CancellationToken.None);
        Assert.All(list.Voters, static v => Assert.True(v.CodeSent));
        Assert.Equal(members, (await _services.Meetings.GetAsync(meeting.Id, CancellationToken.None)).CodesIssued);
        foreach (var code in codes)
        {
            _ = await _services.Ballot.SessionAsync(new BallotCodeRequest { Code = code }, CancellationToken.None);
        }

        // Nobody is mailed twice.
        Assert.Equal(0, (await _services.Voters.SendCodesAsync(meeting.Id, CancellationToken.None)).Sent);
    }
}
