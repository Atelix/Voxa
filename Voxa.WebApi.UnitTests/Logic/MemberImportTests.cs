using Voxa.Abstractions;
using Voxa.Abstractions.Models;
using Voxa.Persistence.Entity;
using Voxa.Services;

namespace Voxa.WebApi.UnitTests.Logic;

/// <summary>The member list the board uploads as CSV, with the club's rules applied.</summary>
public sealed class MemberImportTests : IDisposable
{
    private static readonly DateTime s_meetingStart = new(2027, 2, 2, 17, 45, 0, DateTimeKind.Utc);
    private readonly TestServices _services = new(new DateTimeOffset(2027, 2, 1, 9, 0, 0, TimeSpan.Zero));

    public void Dispose() => _services.Dispose();

    [Fact]
    public async Task MinorsAreLeftOutWhenTheyHaveNoVote()
    {
        var club = ClubSettingsStore.Defaults();
        club.MinorVoting = MinorVoting.None;
        _ = _services.Context.ClubSettings.Add(club);
        _ = await _services.Context.SaveChangesAsync();
        var meetingId = await MeetingAsync();

        var result = await ImportAsync(meetingId, "Anna Adult;anna@example.org;1990-01-01", "Kees Kind;kees@example.org;2014-03-03");

        Assert.Equal(1, result.Imported);
        Assert.Equal(["Kees Kind: minor"], result.Skipped);
    }

    [Fact]
    public async Task AListWithoutVotersIsRefused()
    {
        var meetingId = await MeetingAsync();

        _ = await Assert.ThrowsAsync<DomainValidationException>(() => ImportAsync(meetingId, "Gerda Geschorst;gerda@example.org;;geschorst"));
    }

    [Fact]
    public async Task AnImportReplacesTheListUntilTheCodesAreSent()
    {
        var meetingId = await MeetingAsync();
        _ = await ImportAsync(meetingId, "Anna Adult;anna@example.org;", "Bert Adult;bert@example.org;");
        _ = await ImportAsync(meetingId, "Anna Adult;anna@example.org;");
        var list = await _services.Voters.ListAsync(meetingId, CancellationToken.None);
        Assert.Equal(["Anna Adult"], list.Voters.Select(static v => v.Name));

        _ = await _services.Voters.SendCodesAsync(meetingId, CancellationToken.None);

        _ = await Assert.ThrowsAsync<DomainConflictException>(() => ImportAsync(meetingId, "Carla Nieuw;carla@example.org;"));
    }

    private Task<VoterImportResultModel> ImportAsync(Guid meetingId, params string[] rows) =>
        _services.Voters.ImportAsync(meetingId, new VoterImportRequest { Csv = string.Join('\n', ["naam;email;geboortedatum;status", .. rows]) }, CancellationToken.None);

    private async Task<Guid> MeetingAsync()
    {
        var meeting = await _services.Meetings.CreateAsync(new MeetingRequest { Name = "ALV 2027", StartsAt = s_meetingStart }, CancellationToken.None);
        return meeting.Id;
    }
}
