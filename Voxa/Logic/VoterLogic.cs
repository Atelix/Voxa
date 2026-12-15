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
        var settings = await club.GetAsync(cancellationToken);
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
            Proxies = voters.Count(static v => v.ProxyHolderId is not null),
            ProxyMaxPerHolder = settings.ProxyMaxPerHolder,
            Voters = [.. voters.Select(v => ToModel(v, v.VotingCodeId is { } codeId ? [.. voted[codeId]] : []))],
        };
    }

    public async Task<VoterImportResultModel> ImportAsync(Guid meetingId, VoterImportRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        return await ApplyAsync(meetingId, MemberCsv.Parse(request.Csv), cancellationToken);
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
        // The members this one would vote for by proxy are loaded so their proxy is taken back with them.
        var voter = await context.Voters.Include(static v => v.Proxies).FirstOrDefaultAsync(v => v.Id == voterId, cancellationToken)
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
        // A code for a member who votes by proxy goes to the member who holds the proxy.
        var unsent = await context.Voters.Include(static v => v.ProxyHolder).Where(v => v.MeetingId == meetingId && !v.CodeSent).ToListAsync(cancellationToken);
        var pending = unsent.Where(static v => Recipient(v) is not null).ToList();
        var withoutEmail = unsent.Count - pending.Count;
        // One mail per address: a parent of several youth members, or a member with a proxy, gets all their codes together.
        var batches = pending.GroupBy(static v => Recipient(v)!.Trim().ToUpperInvariant()).Select(static g => g.OrderBy(static v => v.ProxyHolderId is not null).ThenBy(static v => v.Name).ToList()).ToArray();

        int sent = 0, failed = 0;
        foreach (var chunk in batches.Chunk(SaveEvery))
        {
            // A mail that went out must keep its code, so a chunk is never cancelled halfway: a closed page or a timeout
            // stops after the chunk is saved, and the members after it stay pending for the next send.
            if (cancellationToken.IsCancellationRequested)
            {
                break;
            }

            var mails = chunk.Select(batch => PrepareCodes(meeting, settings, batch, Recipient(batch[0])!)).ToArray();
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
        var voter = await context.Voters.Include(static v => v.VotingCode).Include(static v => v.ProxyHolder).FirstOrDefaultAsync(v => v.Id == voterId, cancellationToken)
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
        var to = Mapping.Clean(request.Email) ?? Recipient(voter)
                 ?? throw new DomainValidationException(Texts.Get("Error.ResetNoEmail"));
        // A mail that did not arrive held the codes of everyone at that address, so they all get a new one; otherwise
        // only this member's code is replaced.
        var batch = voter.MailDelivery == MailDelivery.Failed && voter.MailReference is { } reference
            ? await context.Voters.Include(static v => v.VotingCode).Include(static v => v.ProxyHolder)
                           .Where(v => v.MeetingId == voter.MeetingId && v.MailReference == reference && v.VotingCode != null)
                           .OrderBy(static v => v.Name).ToListAsync(cancellationToken)
            : [voter];
        if (!await MailCodesAsync(meeting, settings, batch, to, (member, code) => Rehash(meeting, member, code), cancellationToken))
        {
            throw new DomainValidationException(Texts.Get("Error.ResetRefused"));
        }

        // The address belongs to whoever received the mail: a member who votes by proxy keeps their own.
        foreach (var member in batch.Where(static m => m.ProxyHolderId is null))
        {
            member.Email = to;
        }

        _ = await context.SaveChangesAsync(cancellationToken);
        return new ResetCodeResultModel { Voters = [.. batch.Select(ToModel)], PaperCode = null };
    }

    public async Task<CheckInResultModel> CheckInAsync(Guid voterId, CheckInRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var voter = await context.Voters.Include(static v => v.ProxyHolder).FirstOrDefaultAsync(v => v.Id == voterId, cancellationToken)
                    ?? throw new ObjectNotFoundException(nameof(Voter), voterId);
        var meeting = await EnsureMeetingAsync(voter.MeetingId, cancellationToken);
        if (voter.ProxyHolder is { } holder)
        {
            throw new DomainConflictException(Texts.Format("Error.CheckInHasProxy", holder.Name));
        }

        // A member who already has a code (mailed before the meeting, or signed in before) keeps it: one code per member.
        var issue = !voter.CodeSent;
        // The members this one votes for by proxy get their code with this member's, when they have none yet.
        var proxies = await context.Voters.Where(v => v.ProxyHolderId == voter.Id && !v.CodeSent).OrderBy(static v => v.Name).ToListAsync(cancellationToken);
        var batch = issue ? [voter, .. proxies] : proxies;
        var paperCodes = new Dictionary<Guid, string>();
        if (batch.Count > 0 && request.Method == CodeResetMethod.Paper)
        {
            foreach (var member in batch)
            {
                var code = codes.Generate();
                member.VotingCode = Issue(meeting, code);
                member.CodeSent = true;
                paperCodes[member.Id] = code;
            }
        }
        else if (batch.Count > 0)
        {
            var settings = await club.GetAsync(cancellationToken);
            EnsureSender(settings);
            var to = Mapping.Clean(request.Email) ?? voter.Email
                     ?? throw new DomainValidationException(Texts.Get("Error.ResetNoEmail"));
            // Only this member's codes, also when others share the address: each member signs in for themselves.
            if (!await MailCodesAsync(meeting, settings, batch, to, (member, code) => member.VotingCode = Issue(meeting, code), cancellationToken))
            {
                throw new DomainValidationException(Texts.Get("Error.CheckInRefused"));
            }

            voter.Email = to;
        }

        voter.CheckedIn = true;
        _ = await context.SaveChangesAsync(cancellationToken);
        return new CheckInResultModel
        {
            Voter = ToModel(voter),
            CodeIssued = issue,
            PaperCode = paperCodes.GetValueOrDefault(voter.Id),
            Proxies = [.. proxies.Select(p => new ProxyCodeModel { Voter = ToModel(p), PaperCode = paperCodes.GetValueOrDefault(p.Id) })],
        };
    }

    public async Task<ProxyResultModel> SetProxyAsync(Guid voterId, ProxyRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var voter = await context.Voters.Include(static v => v.VotingCode).FirstOrDefaultAsync(v => v.Id == voterId, cancellationToken)
                    ?? throw new ObjectNotFoundException(nameof(Voter), voterId);
        var meeting = await EnsureMeetingAsync(voter.MeetingId, cancellationToken);
        if (request.HolderId == voter.ProxyHolderId)
        {
            return new ProxyResultModel { Voter = ToModel(voter), PaperCode = null };
        }

        var settings = await club.GetAsync(cancellationToken);
        Voter? holder = null;
        if (request.HolderId is { } holderId)
        {
            holder = await EnsureProxyHolderAsync(voter, holderId, settings, cancellationToken);
        }

        voter.ProxyHolderId = holder?.Id;
        voter.ProxyHolder = holder;
        string? paperCode = null;
        // A code that already went out moves to whoever votes now, like a reset: the old one stops working, so the
        // member and the holder never both hold a working code, and the items it voted on stay voted.
        if (voter.VotingCode is not null && request.Method == CodeResetMethod.Paper)
        {
            paperCode = codes.Generate();
            Rehash(meeting, voter, paperCode);
            voter.MailDelivery = MailDelivery.None;
            voter.MailReference = null;
            voter.MailError = null;
        }
        else if (voter.VotingCode is not null)
        {
            EnsureSender(settings);
            var to = Mapping.Clean(request.Email) ?? Recipient(voter)
                     ?? throw new DomainValidationException(Texts.Get("Error.ResetNoEmail"));
            if (!await MailCodesAsync(meeting, settings, [voter], to, (member, code) => Rehash(meeting, member, code), cancellationToken))
            {
                throw new DomainValidationException(Texts.Get("Error.ResetRefused"));
            }

            if (holder is null)
            {
                voter.Email = to;
            }
        }

        _ = await context.SaveChangesAsync(cancellationToken);
        return new ProxyResultModel { Voter = ToModel(voter), PaperCode = paperCode };
    }

    public async Task<PaperCodesModel> CreatePaperCodesAsync(Guid meetingId, PaperCodesRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var meeting = await EnsureMeetingAsync(meetingId, cancellationToken);
        // One code per member: slips only for members without an address who have no code yet, so the board cannot
        // make extra codes. Each slip names its member and its hash is linked to them, so a lost slip can be reset.
        var served = await context.Voters.Include(static v => v.ProxyHolder)
                                  .Where(v => v.MeetingId == meetingId && !v.CodeSent && (v.ProxyHolder != null ? v.ProxyHolder.Email == null : v.Email == null))
                                  .OrderBy(static v => v.Name).Take(request.Count + 1).ToListAsync(cancellationToken);
        if (request.Count > served.Count)
        {
            throw new DomainValidationException(Texts.Format("Error.PaperTooMany", served.Count));
        }

        // The slip is for the member, so it is in the meeting's language, like the code mail.
        var language = CodeMail.Language(meeting, await club.GetAsync(cancellationToken));
        var created = new List<PaperCodeModel>(request.Count);
        foreach (var voter in served.Take(request.Count))
        {
            var code = codes.Generate();
            voter.VotingCode = Issue(meeting, code);
            voter.CodeSent = true;
            var name = voter.ProxyHolder is { } holder ? Texts.FormatIn(language, "Voter.ProxyName", voter.Name, holder.Name) : voter.Name;
            created.Add(new PaperCodeModel { Name = name, Code = code });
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
    /// have been sent the list is never replaced.
    /// </summary>
    private async Task<VoterImportResultModel> ApplyAsync(Guid meetingId, IReadOnlyList<ImportedMember> members, CancellationToken cancellationToken)
    {
        var meeting = await EnsureMeetingAsync(meetingId, cancellationToken);
        var existing = await context.Voters.Where(v => v.MeetingId == meetingId).ToListAsync(cancellationToken);
        if (existing.Any(static v => v.CodeSent))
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

        if (voters.Count == 0)
        {
            throw new DomainValidationException(Texts.Get("Error.ListEmpty"));
        }

        context.Voters.RemoveRange(existing);
        context.Voters.AddRange(voters);
        _ = await context.SaveChangesAsync(cancellationToken);
        return new VoterImportResultModel
        {
            Imported = voters.Count,
            ViaGuardian = voters.Count(static v => v.GuardianName is not null),
            WithoutEmail = voters.Count(static v => v.Email is null),
            Skipped = skipped,
        };
    }

    /// <summary>
    /// Checks that the member <paramref name="holderId"/> may vote for <paramref name="voter"/>: proxy voting is on, the holder is
    /// another member of the meeting, neither passes a vote on twice (no chains), and the holder stays within the limit.
    /// </summary>
    private async Task<Voter> EnsureProxyHolderAsync(Voter voter, Guid holderId, ClubSettings settings, CancellationToken cancellationToken)
    {
        if (settings.ProxyMaxPerHolder <= 0)
        {
            throw new DomainValidationException(Texts.Get("Error.ProxyOff"));
        }

        var holder = await context.Voters.FirstOrDefaultAsync(v => v.Id == holderId && v.MeetingId == voter.MeetingId, cancellationToken)
                     ?? throw new ObjectNotFoundException(nameof(Voter), holderId);
        if (holder.Id == voter.Id)
        {
            throw new DomainValidationException(Texts.Get("Error.ProxySelf"));
        }

        if (holder.ProxyHolderId is not null)
        {
            throw new DomainValidationException(Texts.Format("Error.ProxyHolderGaveProxy", holder.Name));
        }

        if (await context.Voters.AnyAsync(v => v.ProxyHolderId == voter.Id, cancellationToken))
        {
            throw new DomainValidationException(Texts.Format("Error.ProxyVoterHolds", voter.Name));
        }

        var held = await context.Voters.CountAsync(v => v.ProxyHolderId == holder.Id && v.Id != voter.Id, cancellationToken);
        if (held >= settings.ProxyMaxPerHolder)
        {
            throw new DomainValidationException(Texts.Format("Error.ProxyLimit", holder.Name, settings.ProxyMaxPerHolder));
        }

        return holder;
    }

    /// <summary>Where a member's code goes: the proxy holder's address when someone votes for them, else their own.</summary>
    private static string? Recipient(Voter voter) => voter.ProxyHolder is { } holder ? holder.Email : voter.Email;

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
        foreach (var (voter, code) in prepared.Codes)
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
        ProxyHolderId = voter.ProxyHolderId,
    };

    private sealed record PreparedMail(MailedCode[] Codes, OutgoingMail Message, Guid Reference);
}
