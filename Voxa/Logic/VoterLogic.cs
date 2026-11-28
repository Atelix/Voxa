using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Voxa.Abstractions;
using Voxa.Abstractions.Logic;
using Voxa.Abstractions.Models;
using Voxa.Abstractions.Services;
using Voxa.Persistence.Entity;
using Voxa.Services;

namespace Voxa.Logic;

/// <summary>
/// The voter list and the codes. A code exists in readable form only in memory while its mail is sent: the database
/// gets its hash, and nothing records which voter it went to. Voters are sent in random order, so the order of the
/// stored hashes says nothing about the order of the list either.
/// </summary>
public sealed class VoterLogic(
    VoxaContext context,
    ClubSettingsStore club,
    ICodeService codes,
    IMailSender mail,
    IOptions<AppOptions> app,
    IOptions<MailOptions> mailOptions) : IVoterLogic
{
    private const int SaveEvery = 25;

    public async Task<VoterListModel> ListAsync(Guid meetingId, CancellationToken cancellationToken)
    {
        var meeting = await EnsureMeetingAsync(meetingId, cancellationToken);
        var voters = await context.Voters.AsNoTracking().Where(v => v.MeetingId == meetingId).OrderBy(static v => v.Name).ToListAsync(cancellationToken);
        return new VoterListModel
        {
            Total = voters.Count,
            ViaGuardian = voters.Count(static v => v.GuardianName is not null),
            WithoutEmail = voters.Count(static v => v.Email is null),
            CodesSent = voters.Count(static v => v.CodeSent),
            DeliveryTracking = mailOptions.Value.TracksDelivery,
            Undelivered = voters.Count(static v => v.MailDelivery == MailDelivery.Failed),
            CodesResent = meeting.CodesResent,
            Voters = [.. voters.Select(ToModel)],
        };
    }

    public async Task<VoterImportResultModel> ImportAsync(Guid meetingId, VoterImportRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        return await ApplyAsync(meetingId, MemberCsv.Parse(request.Csv), addAfterCodes: false, cancellationToken);
    }

    public async Task<IReadOnlyList<ImportMeetingModel>> ImportTargetsAsync(CancellationToken cancellationToken)
    {
        var meetings = await context.Meetings.AsNoTracking()
                                    .Where(static m => m.Status != MeetingStatus.Archived)
                                    .OrderBy(static m => m.StartsAt)
                                    .Select(m => new
                                    {
                                        m.Id,
                                        m.Name,
                                        m.StartsAt,
                                        m.Status,
                                        Voters = context.Voters.Count(v => v.MeetingId == m.Id),
                                        CodesSent = context.Voters.Any(v => v.MeetingId == m.Id && v.CodeSent),
                                    })
                                    .ToListAsync(cancellationToken);
        return [.. meetings.Select(static m => new ImportMeetingModel
        {
            Id = m.Id,
            Name = m.Name,
            StartsAt = m.StartsAt,
            Status = m.Status,
            VoterCount = m.Voters,
            ImportMode = m.CodesSent ? VoterImportMode.Added : VoterImportMode.Replaced,
        })];
    }

    public async Task<VoterImportResultModel> ImportMembersAsync(Guid meetingId, MemberImportRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var members = request.Members.Select(static m =>
        {
            // The code goes to the first parent or guardian with an address, and the mail greets that person.
            var guardian = m.Guardians?.FirstOrDefault(static g => Mapping.Clean(g.Email) is not null) ?? m.Guardians?.FirstOrDefault();
            return new ImportedMember
            {
                Name = m.Name,
                Email = m.Email,
                BirthDate = m.BirthDate,
                Suspended = m.Suspended,
                GuardianName = guardian?.Name,
                GuardianEmail = guardian?.Email,
            };
        }).ToList();
        return await ApplyAsync(meetingId, members, addAfterCodes: true, cancellationToken);
    }

    public async Task<VoterModel> AddAsync(Guid meetingId, VoterRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var meeting = await EnsureMeetingAsync(meetingId, cancellationToken);
        var voter = new Voter
        {
            MeetingId = meeting.Id,
            Name = Mapping.Clean(request.Name) ?? throw new DomainValidationException(Texts.Get("Error.VoterNameRequired")),
            Email = Mapping.Clean(request.Email),
            GuardianName = Mapping.Clean(request.GuardianName),
        };
        _ = context.Voters.Add(voter);
        _ = await context.SaveChangesAsync(cancellationToken);
        return ToModel(voter);
    }

    public async Task DeleteAsync(Guid voterId, CancellationToken cancellationToken)
    {
        var voter = await context.Voters.FirstOrDefaultAsync(v => v.Id == voterId, cancellationToken)
                    ?? throw new ObjectNotFoundException(nameof(Voter), voterId);
        if (voter.CodeSent)
        {
            throw new DomainConflictException(Texts.Get("Error.VoterHasCode"));
        }

        _ = context.Voters.Remove(voter);
        _ = await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<SendCodesResultModel> SendCodesAsync(Guid meetingId, CancellationToken cancellationToken)
    {
        var meeting = await EnsureMeetingAsync(meetingId, cancellationToken);
        var settings = await club.GetAsync(cancellationToken);
        EnsureSender(settings);
        var pending = await context.Voters.Where(v => v.MeetingId == meetingId && !v.CodeSent && v.Email != null).ToListAsync(cancellationToken);
        var withoutEmail = await context.Voters.CountAsync(v => v.MeetingId == meetingId && !v.CodeSent && v.Email == null, cancellationToken);
        // One mail per address: a parent of several youth members gets all their codes together. The mails go out in
        // random order, and so do the codes within one mail's batch, so no order in the database follows the list.
        var batches = pending.GroupBy(static v => v.Email!.Trim().ToUpperInvariant()).Select(static g => g.OrderBy(static v => v.Name).ToList()).ToArray();
        RandomNumberGenerator.Shuffle(batches.AsSpan());

        int sent = 0, failed = 0, unsaved = 0;
        foreach (var batch in batches)
        {
            if (!await MailCodesAsync(meeting, settings, batch, batch[0].Email!, resent: false, cancellationToken))
            {
                failed += batch.Count;
                continue;
            }

            sent += batch.Count;
            unsaved += batch.Count;
            if (unsaved >= SaveEvery)
            {
                _ = await context.SaveChangesAsync(cancellationToken);
                unsaved = 0;
            }
        }

        _ = await context.SaveChangesAsync(cancellationToken);
        return new SendCodesResultModel { Sent = sent, Failed = failed, WithoutEmail = withoutEmail };
    }

    public async Task<VoterModel> ResendCodeAsync(Guid voterId, ResendCodeRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var voter = await context.Voters.FirstOrDefaultAsync(v => v.Id == voterId, cancellationToken)
                    ?? throw new ObjectNotFoundException(nameof(Voter), voterId);
        var meeting = await EnsureMeetingAsync(voter.MeetingId, cancellationToken);
        // Only a failure the provider reported (through a signed event) allows a new code, so the board cannot make
        // extra codes at will: one new code per undelivered one.
        if (voter.MailDelivery != MailDelivery.Failed || voter.MailReference is null)
        {
            throw new DomainConflictException(Texts.Get("Error.ResendNotFailed"));
        }

        var settings = await club.GetAsync(cancellationToken);
        EnsureSender(settings);
        // Everyone in the undelivered mail (a shared address) gets a new code in one new mail.
        var batch = await context.Voters.Where(v => v.MeetingId == voter.MeetingId && v.MailReference == voter.MailReference)
                                 .OrderBy(static v => v.Name).ToListAsync(cancellationToken);
        var to = Mapping.Clean(request.Email) ?? voter.Email
                 ?? throw new DomainValidationException(Texts.Get("Error.ResendNoEmail"));
        if (!await MailCodesAsync(meeting, settings, batch, to, resent: true, cancellationToken))
        {
            throw new DomainValidationException(Texts.Get("Error.ResendRefused"));
        }

        foreach (var member in batch)
        {
            member.Email = to;
        }

        _ = await context.SaveChangesAsync(cancellationToken);
        return ToModel(voter);
    }

    public async Task<PaperCodesModel> CreatePaperCodesAsync(Guid meetingId, PaperCodesRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var meeting = await EnsureMeetingAsync(meetingId, cancellationToken);
        // One code per member: slips only for members without an address who have no code yet, so the board cannot
        // make extra codes (which would be extra votes nobody could trace).
        var served = await context.Voters.Where(v => v.MeetingId == meetingId && !v.CodeSent && v.Email == null)
                                  .OrderBy(static v => v.Name).Take(request.Count + 1).ToListAsync(cancellationToken);
        if (request.Count > served.Count)
        {
            throw new DomainValidationException(Texts.Format("Error.PaperTooMany", served.Count));
        }

        var created = new List<string>(request.Count);
        for (var i = 0; i < request.Count; i++)
        {
            var code = codes.Generate();
            Issue(meeting, code);
            created.Add(code);
        }

        // Mark that many voters without an address as served, so they are not counted twice.
        foreach (var voter in served.Take(request.Count))
        {
            voter.CodeSent = true;
        }

        _ = await context.SaveChangesAsync(cancellationToken);
        return new PaperCodesModel { Codes = created };
    }

    public async Task SendTestMailAsync(Guid meetingId, TestMailRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var meeting = await EnsureMeetingAsync(meetingId, cancellationToken);
        var settings = await club.GetAsync(cancellationToken);
        EnsureSender(settings);
        var example = new Voter { Name = Texts.GetIn(CodeMail.Language(meeting, settings), "Mail.ExampleName"), GuardianName = null };
        // A fresh code that is never stored, so the example cannot be used to vote.
        var message = CodeMail.Build(meeting, settings, [new MailedCode(example, codes.Generate())], request.Email, app.Value);
        if (!await mail.SendAsync(message with { Subject = "[Test] " + message.Subject }, cancellationToken))
        {
            throw new DomainValidationException(Texts.Get("Error.TestMailRefused"));
        }
    }

    /// <summary>
    /// Applies the club's rules (suspension, minors) to a member list and makes it the meeting's voter list. Once codes
    /// have been sent the list is never replaced: with <paramref name="addAfterCodes"/> the members who are not on it yet
    /// are added, otherwise the import is refused.
    /// </summary>
    private async Task<VoterImportResultModel> ApplyAsync(Guid meetingId, IReadOnlyList<ImportedMember> members, bool addAfterCodes, CancellationToken cancellationToken)
    {
        var meeting = await EnsureMeetingAsync(meetingId, cancellationToken);
        var existing = await context.Voters.Where(v => v.MeetingId == meetingId).ToListAsync(cancellationToken);
        var adding = existing.Any(static v => v.CodeSent);
        if (adding && !addAfterCodes)
        {
            throw new DomainConflictException(Texts.Get("Error.ListCodesSent"));
        }

        var settings = await club.GetAsync(cancellationToken);
        var meetingDay = DateOnly.FromDateTime(ClubTime.ToLocal(meeting.StartsAt));
        var skipped = new List<string>();
        var voters = new List<Voter>();
        foreach (var member in members)
        {
            if (member.Suspended)
            {
                skipped.Add(Texts.Format("Voter.SkippedSuspended", member.Name));
                continue;
            }

            var minor = member.BirthDate is { } birth && birth.AddYears(settings.AdultAge) > meetingDay;
            if (minor && settings.MinorVoting == MinorVoting.None)
            {
                skipped.Add(Texts.Format("Voter.SkippedMinor", member.Name));
                continue;
            }

            var viaGuardian = minor && settings.MinorVoting == MinorVoting.Guardian;
            var voter = new Voter
            {
                MeetingId = meetingId,
                Name = member.Name.Trim(),
                Email = Mapping.Clean(viaGuardian ? member.GuardianEmail : member.Email),
                GuardianName = viaGuardian ? Mapping.Clean(member.GuardianName) ?? Texts.GetIn(CodeMail.Language(meeting, settings), "Voter.Guardian") : null,
            };
            if (voters.Any(v => SameVoter(v, voter)))
            {
                skipped.Add(Texts.Format("Voter.SkippedDuplicate", member.Name));
                continue;
            }

            voters.Add(voter);
        }

        var alreadyListed = 0;
        if (adding)
        {
            // By name only: a member whose address changed after the codes went out must not get a second code. Two
            // members with the same name are rare; the board adds the second one by hand.
            alreadyListed = voters.RemoveAll(v => existing.Any(e => string.Equals(e.Name, v.Name, StringComparison.OrdinalIgnoreCase)));
        }
        else
        {
            if (voters.Count == 0)
            {
                throw new DomainValidationException(Texts.Get("Error.ListEmpty"));
            }

            context.Voters.RemoveRange(existing);
        }

        context.Voters.AddRange(voters);
        _ = await context.SaveChangesAsync(cancellationToken);
        return new VoterImportResultModel
        {
            Mode = adding ? VoterImportMode.Added : VoterImportMode.Replaced,
            Imported = voters.Count,
            AlreadyListed = alreadyListed,
            ViaGuardian = voters.Count(static v => v.GuardianName is not null),
            WithoutEmail = voters.Count(static v => v.Email is null),
            Skipped = skipped,
        };
    }

    /// <summary>One member is one voter: the same name with the same address (or both without one) is a duplicate.</summary>
    private static bool SameVoter(Voter a, Voter b) =>
        string.Equals(a.Name, b.Name, StringComparison.OrdinalIgnoreCase) && string.Equals(a.Email, b.Email, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Mails a fresh code to each voter of one address and, once the provider took the mail, stores the hashes. The
    /// mail carries a new random reference for the delivery events; the codes are shuffled before they are stored.
    /// </summary>
    /// <returns>False when the provider refused the mail; nothing is stored then.</returns>
    private async Task<bool> MailCodesAsync(Meeting meeting, ClubSettings settings, IReadOnlyList<Voter> batch, string to, bool resent, CancellationToken cancellationToken)
    {
        var reference = Guid.NewGuid();
        var mailed = batch.Select(v => new MailedCode(v, codes.Generate())).ToArray();
        var message = CodeMail.Build(meeting, settings, mailed, to, app.Value) with { Reference = reference };
        if (!await mail.SendAsync(message, cancellationToken))
        {
            return false;
        }

        RandomNumberGenerator.Shuffle(mailed.AsSpan());
        foreach (var (voter, code) in mailed)
        {
            Issue(meeting, code, resent);
            voter!.CodeSent = true;
            voter.MailReference = reference;
            // The test mailbox has nobody to bounce, so its mail counts as delivered at once.
            voter.MailDelivery = mail.IsTrial ? MailDelivery.Delivered : MailDelivery.Sent;
            voter.MailError = null;
        }

        return true;
    }

    /// <summary>
    /// Stores a code's hash. A code sent again after a failed delivery is not a new voter, so it does not count as
    /// issued (the turnout's base) but as resent.
    /// </summary>
    private void Issue(Meeting meeting, string code, bool resent = false)
    {
        _ = context.VotingCodes.Add(new VotingCode { Id = Guid.NewGuid(), MeetingId = meeting.Id, Hash = codes.Hash(codes.Normalize(code)!) });
        if (resent)
        {
            meeting.CodesResent++;
        }
        else
        {
            meeting.CodesIssued++;
        }

        meeting.Status = MeetingStatus.Ready;
    }

    private void EnsureSender(ClubSettings settings)
    {
        if (!mail.IsTrial && string.IsNullOrWhiteSpace(settings.MailFromAddress))
        {
            throw new DomainValidationException(Texts.Get("Error.SenderMissing"));
        }
    }

    private async Task<Meeting> EnsureMeetingAsync(Guid meetingId, CancellationToken cancellationToken)
    {
        var meeting = await context.Meetings.FirstOrDefaultAsync(m => m.Id == meetingId, cancellationToken)
                      ?? throw new ObjectNotFoundException(nameof(Meeting), meetingId);
        MeetingLogic.EnsureNotArchived(meeting);
        return meeting;
    }

    private static VoterModel ToModel(Voter voter) => new()
    {
        Id = voter.Id,
        Name = voter.Name,
        Email = voter.Email,
        GuardianName = voter.GuardianName,
        CodeSent = voter.CodeSent,
        MailDelivery = voter.MailDelivery,
        MailError = voter.MailError,
    };
}
