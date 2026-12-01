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
/// The voter list and the codes. A code exists in readable form only in memory while its mail is sent or its slip is
/// shown: the database gets its keyed hash, linked to the member like a password, so the board can reset a lost code.
/// Votes never refer to a code (they are counters), so the link tells who holds a code, not what they voted.
/// </summary>
public sealed class VoterLogic(
    VoxaContext context,
    ClubSettingsStore club,
    ICodeService codes,
    IMailSender mail,
    IOptions<AppOptions> app,
    IOptions<MailOptions> mailOptions) : IVoterLogic
{
    /// <summary>Mails sent between two saves, so a crash loses track of few codes.</summary>
    private const int SaveEvery = 25;

    /// <summary>Mails sent at the same time; one after another, a few hundred members would take minutes.</summary>
    private const int ParallelMails = 8;

    public async Task<VoterListModel> ListAsync(Guid meetingId, CancellationToken cancellationToken)
    {
        var meeting = await EnsureMeetingAsync(meetingId, cancellationToken);
        var voters = await context.Voters.AsNoTracking().Where(v => v.MeetingId == meetingId).OrderBy(static v => v.Name).ToListAsync(cancellationToken);
        // Which items each member's code voted on: participation only, the choice is never stored.
        var voted = (await context.CodeUses.AsNoTracking()
                                  .Where(u => u.VotingCode.MeetingId == meetingId)
                                  .Select(static u => new { u.VotingCodeId, u.AgendaItemId })
                                  .ToListAsync(cancellationToken))
                    .ToLookup(static u => u.VotingCodeId, static u => u.AgendaItemId);
        return new VoterListModel
        {
            Total = voters.Count,
            ViaGuardian = voters.Count(static v => v.GuardianName is not null),
            WithoutEmail = voters.Count(static v => v.Email is null),
            CodesSent = voters.Count(static v => v.CodeSent),
            CheckedIn = voters.Count(static v => v.CheckedIn),
            DeliveryTracking = mailOptions.Value.TracksDelivery,
            Undelivered = voters.Count(static v => v.MailDelivery == MailDelivery.Failed),
            CodesReset = meeting.CodesReset,
            Voters = [.. voters.Select(v => ToModel(v, v.VotingCodeId is { } codeId ? [.. voted[codeId]] : []))],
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

        int sent = 0, failed = 0;
        foreach (var chunk in batches.Chunk(SaveEvery))
        {
            // A mail that went out must keep its code, so a chunk is never cancelled halfway: a closed page or a timeout
            // stops after the chunk is saved, and the members after it stay pending for the next send.
            if (cancellationToken.IsCancellationRequested)
            {
                break;
            }

            var mails = chunk.Select(batch => PrepareCodes(meeting, settings, batch, batch[0].Email!)).ToArray();
            var delivered = new bool[mails.Length];
            await Parallel.ForEachAsync(
                Enumerable.Range(0, mails.Length),
                new ParallelOptions { MaxDegreeOfParallelism = ParallelMails },
                async (i, token) => delivered[i] = await mail.SendAsync(mails[i].Message, token));
            for (var i = 0; i < mails.Length; i++)
            {
                if (!delivered[i])
                {
                    failed += mails[i].Codes.Length;
                    continue;
                }

                StoreCodes(mails[i], (voter, code) => voter.VotingCode = Issue(meeting, code));
                sent += mails[i].Codes.Length;
            }

            _ = await context.SaveChangesAsync(CancellationToken.None);
        }

        return new SendCodesResultModel { Sent = sent, Failed = failed, WithoutEmail = withoutEmail };
    }

    public async Task<ResetCodeResultModel> ResetCodeAsync(Guid voterId, ResetCodeRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var voter = await context.Voters.Include(static v => v.VotingCode).FirstOrDefaultAsync(v => v.Id == voterId, cancellationToken)
                    ?? throw new ObjectNotFoundException(nameof(Voter), voterId);
        var meeting = await EnsureMeetingAsync(voter.MeetingId, cancellationToken);
        if (voter.VotingCode is null)
        {
            throw new DomainConflictException(Texts.Get("Error.ResetNoCode"));
        }

        if (request.Method == CodeResetMethod.Paper)
        {
            var code = codes.Generate();
            Rehash(meeting, voter, code);
            voter.MailDelivery = MailDelivery.None;
            voter.MailReference = null;
            voter.MailError = null;
            _ = await context.SaveChangesAsync(cancellationToken);
            return new ResetCodeResultModel { Voters = [ToModel(voter)], PaperCode = code };
        }

        var settings = await club.GetAsync(cancellationToken);
        EnsureSender(settings);
        var to = Mapping.Clean(request.Email) ?? voter.Email
                 ?? throw new DomainValidationException(Texts.Get("Error.ResetNoEmail"));
        // A mail that did not arrive held the codes of everyone at that address, so they all get a new one; otherwise
        // only this member's code is replaced.
        var batch = voter.MailDelivery == MailDelivery.Failed && voter.MailReference is { } reference
            ? await context.Voters.Include(static v => v.VotingCode)
                           .Where(v => v.MeetingId == voter.MeetingId && v.MailReference == reference && v.VotingCode != null)
                           .OrderBy(static v => v.Name).ToListAsync(cancellationToken)
            : [voter];
        if (!await MailCodesAsync(meeting, settings, batch, to, (member, code) => Rehash(meeting, member, code), cancellationToken))
        {
            throw new DomainValidationException(Texts.Get("Error.ResetRefused"));
        }

        foreach (var member in batch)
        {
            member.Email = to;
        }

        _ = await context.SaveChangesAsync(cancellationToken);
        return new ResetCodeResultModel { Voters = [.. batch.Select(ToModel)], PaperCode = null };
    }

    public async Task<CheckInResultModel> CheckInAsync(Guid voterId, CheckInRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var voter = await context.Voters.FirstOrDefaultAsync(v => v.Id == voterId, cancellationToken)
                    ?? throw new ObjectNotFoundException(nameof(Voter), voterId);
        var meeting = await EnsureMeetingAsync(voter.MeetingId, cancellationToken);
        string? paperCode = null;
        // A member who already has a code (mailed before the meeting, or signed in before) keeps it: one code per member.
        var issue = !voter.CodeSent;
        if (issue && request.Method == CodeResetMethod.Paper)
        {
            paperCode = codes.Generate();
            voter.VotingCode = Issue(meeting, paperCode);
            voter.CodeSent = true;
        }
        else if (issue)
        {
            var settings = await club.GetAsync(cancellationToken);
            EnsureSender(settings);
            var to = Mapping.Clean(request.Email) ?? voter.Email
                     ?? throw new DomainValidationException(Texts.Get("Error.ResetNoEmail"));
            // Only this member's code, also when others share the address: each member signs in for themselves.
            if (!await MailCodesAsync(meeting, settings, [voter], to, (member, code) => member.VotingCode = Issue(meeting, code), cancellationToken))
            {
                throw new DomainValidationException(Texts.Get("Error.CheckInRefused"));
            }

            voter.Email = to;
        }

        voter.CheckedIn = true;
        _ = await context.SaveChangesAsync(cancellationToken);
        return new CheckInResultModel { Voter = ToModel(voter), CodeIssued = issue, PaperCode = paperCode };
    }

    public async Task<PaperCodesModel> CreatePaperCodesAsync(Guid meetingId, PaperCodesRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var meeting = await EnsureMeetingAsync(meetingId, cancellationToken);
        // One code per member: slips only for members without an address who have no code yet, so the board cannot
        // make extra codes. Each slip names its member and its hash is linked to them, so a lost slip can be reset.
        var served = await context.Voters.Where(v => v.MeetingId == meetingId && !v.CodeSent && v.Email == null)
                                  .OrderBy(static v => v.Name).Take(request.Count + 1).ToListAsync(cancellationToken);
        if (request.Count > served.Count)
        {
            throw new DomainValidationException(Texts.Format("Error.PaperTooMany", served.Count));
        }

        var created = new List<PaperCodeModel>(request.Count);
        foreach (var voter in served.Take(request.Count))
        {
            var code = codes.Generate();
            voter.VotingCode = Issue(meeting, code);
            voter.CodeSent = true;
            created.Add(new PaperCodeModel { Name = voter.Name, Code = code });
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
    /// Mails a fresh code to each voter of one address and, once the provider took the mail, has
    /// <paramref name="store"/> store each hash for its voter. The mail carries a new random reference for the
    /// delivery events.
    /// </summary>
    /// <returns>False when the provider refused the mail; nothing is stored then.</returns>
    private async Task<bool> MailCodesAsync(Meeting meeting, ClubSettings settings, IReadOnlyList<Voter> batch, string to, Action<Voter, string> store, CancellationToken cancellationToken)
    {
        var prepared = PrepareCodes(meeting, settings, batch, to);
        if (!await mail.SendAsync(prepared.Message, cancellationToken))
        {
            return false;
        }

        StoreCodes(prepared, store);
        return true;
    }

    /// <summary>New codes for one address and the mail that carries them; nothing is stored until the mail went out.</summary>
    private PreparedMail PrepareCodes(Meeting meeting, ClubSettings settings, IReadOnlyList<Voter> batch, string to)
    {
        var reference = Guid.NewGuid();
        var mailed = batch.Select(v => new MailedCode(v, codes.Generate())).ToArray();
        var message = CodeMail.Build(meeting, settings, mailed, to, app.Value) with { Reference = reference };
        return new PreparedMail(mailed, message, reference);
    }

    private void StoreCodes(PreparedMail prepared, Action<Voter, string> store)
    {
        var mailed = prepared.Codes;
        RandomNumberGenerator.Shuffle(mailed.AsSpan());
        foreach (var (voter, code) in mailed)
        {
            store(voter!, code);
            voter!.CodeSent = true;
            voter.MailReference = prepared.Reference;
            // The test mailbox has nobody to bounce, so its mail counts as delivered at once.
            voter.MailDelivery = mail.IsTrial ? MailDelivery.Delivered : MailDelivery.Sent;
            voter.MailError = null;
        }
    }

    /// <summary>Stores a new code's hash for one member.</summary>
    private VotingCode Issue(Meeting meeting, string code)
    {
        var stored = new VotingCode { Id = Guid.NewGuid(), MeetingId = meeting.Id, Hash = codes.Hash(codes.Normalize(code)!) };
        _ = context.VotingCodes.Add(stored);
        meeting.CodesIssued++;
        meeting.Status = MeetingStatus.Ready;
        return stored;
    }

    /// <summary>
    /// Replaces a member's code like a password reset: the stored hash changes, so the old code stops working, and the
    /// uses stay, so the items the old code voted on count as voted for the new one. The turnout's base does not change.
    /// </summary>
    private void Rehash(Meeting meeting, Voter voter, string code)
    {
        voter.VotingCode!.Hash = codes.Hash(codes.Normalize(code)!);
        meeting.CodesReset++;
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

    private static VoterModel ToModel(Voter voter) => ToModel(voter, []);

    private static VoterModel ToModel(Voter voter, IReadOnlyList<Guid> votedItemIds) => new()
    {
        Id = voter.Id,
        Name = voter.Name,
        Email = voter.Email,
        GuardianName = voter.GuardianName,
        CodeSent = voter.CodeSent,
        CheckedIn = voter.CheckedIn,
        MailDelivery = voter.MailDelivery,
        MailError = voter.MailError,
        VotedItemIds = votedItemIds,
    };

    private sealed record PreparedMail(MailedCode[] Codes, OutgoingMail Message, Guid Reference);
}
