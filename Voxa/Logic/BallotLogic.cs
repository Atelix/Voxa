using Microsoft.EntityFrameworkCore;
using Voxa.Abstractions;
using Voxa.Abstractions.Logic;
using Voxa.Abstractions.Models;
using Voxa.Abstractions.Services;
using Voxa.Persistence.Entity;
using Voxa.Services;

namespace Voxa.Logic;

/// <summary>
/// Voting with a code. A vote is stored only by raising counters (ballots per item and channel, choices per option and
/// channel) and by marking the code as used on that item, in one transaction. No row describes a single vote, so the
/// database cannot tell who chose what, nor in which order votes arrived.
/// </summary>
public sealed class BallotLogic(VoxaContext context, ICodeService codes, IAttemptLimiter limiter, IClientIdentity client, TimeProvider time) : IBallotLogic
{
    /// <summary>
    /// Wrong codes from one network address (an IPv6 /64) before it waits ten minutes. Loose, because a whole hall can
    /// share one address; the code length (<see cref="CodeService.Length"/>) is what makes guessing hopeless.
    /// </summary>
    public const int AddressFailures = 60;

    public async Task<BallotSessionModel> SessionAsync(BallotCodeRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var code = await FindCodeAsync(request.Code, cancellationToken);
        var meeting = code.Meeting;
        var now = time.GetUtcNow().UtcDateTime;
        var used = code.Uses.Select(static u => u.AgendaItemId).ToHashSet();
        return new BallotSessionModel
        {
            MeetingName = meeting.Name,
            StartsAt = meeting.StartsAt,
            Location = meeting.Location,
            AdvanceOpensAt = meeting.AdvanceVoting ? meeting.AdvanceOpensAt : null,
            Phase = Phase(meeting, now),
            Items = [.. meeting.Items.OrderBy(static i => i.Position).Select(i => new BallotItemModel
            {
                Id = i.Id,
                Position = i.Position,
                Title = i.Title,
                Description = i.Description,
                Kind = i.Kind,
                Seats = i.Seats,
                Status = used.Contains(i.Id) ? BallotItemStatus.Voted
                    : i.State == AgendaItemState.Closed ? BallotItemStatus.Closed
                    : IsVotable(meeting, i, now) ? BallotItemStatus.Open
                    : BallotItemStatus.Pending,
                Options = Mapping.Options(i),
            })],
        };
    }

    public async Task VoteAsync(VoteRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var code = await FindCodeAsync(request.Code, cancellationToken);
        var item = code.Meeting.Items.FirstOrDefault(i => i.Id == request.ItemId)
                   ?? throw new ObjectNotFoundException(nameof(AgendaItem), request.ItemId);
        var now = time.GetUtcNow().UtcDateTime;
        if (!IsVotable(code.Meeting, item, now))
        {
            throw new DomainForbiddenException(Texts.Get("Error.ItemNotOpen"));
        }

        if (code.Uses.Any(u => u.AgendaItemId == item.Id))
        {
            throw new DomainConflictException(Texts.Get("Error.AlreadyVoted"));
        }

        var chosen = ValidChoice(item, request.OptionIds);
        var channel = now < code.Meeting.StartsAt ? VoteChannel.Advance : VoteChannel.Hall;
        var codeId = code.Id;
        context.ChangeTracker.Clear();
        try
        {
            await WriteVoteAsync(codeId, item.Id, chosen, channel, cancellationToken);
        }
        catch (DbUpdateException)
        {
            // A second request with this code stored its use first: the use's primary key refuses this one.
            context.ChangeTracker.Clear();
            if (await context.CodeUses.AnyAsync(u => u.VotingCodeId == codeId && u.AgendaItemId == item.Id, cancellationToken))
            {
                throw new DomainConflictException(Texts.Get("Error.AlreadyVoted"));
            }

            throw;
        }
    }

    /// <summary>Whether a code may vote on the item now: it is open live, or advance voting runs for it.</summary>
    public static bool IsVotable(Meeting meeting, AgendaItem item, DateTime now)
    {
        ArgumentNullException.ThrowIfNull(meeting);
        ArgumentNullException.ThrowIfNull(item);
        if (meeting.Status != MeetingStatus.Ready)
        {
            return false;
        }

        return item.State == AgendaItemState.Open
               || (item.State == AgendaItemState.Pending && meeting.AdvanceVoting && item.AdvanceVoting
                   && meeting.AdvanceOpensAt <= now && now < meeting.StartsAt);
    }

    public static VotingPhase Phase(Meeting meeting, DateTime now)
    {
        ArgumentNullException.ThrowIfNull(meeting);
        if (meeting.Items.Count > 0 && meeting.Items.All(static i => i.State == AgendaItemState.Closed))
        {
            return VotingPhase.Ended;
        }

        if (now >= meeting.StartsAt || meeting.Items.Any(static i => i.State == AgendaItemState.Open))
        {
            return VotingPhase.Meeting;
        }

        return meeting.AdvanceVoting && meeting.AdvanceOpensAt <= now ? VotingPhase.Advance : VotingPhase.NotYetOpen;
    }

    /// <summary>
    /// Marks the code as used on the item and raises the counters, in one transaction. PostgreSQL raises each counter in
    /// a single statement, so votes arriving together wait briefly for each other's row lock instead of failing.
    /// </summary>
    private async Task WriteVoteAsync(Guid codeId, Guid itemId, List<Guid> chosen, VoteChannel channel, CancellationToken cancellationToken)
    {
        _ = context.CodeUses.Add(new CodeUse { VotingCodeId = codeId, AgendaItemId = itemId });
        if (!context.Database.IsRelational())
        {
            // The in-memory provider of the unit tests runs no SQL and has no transactions.
            await IncrementTrackedAsync(itemId, chosen, channel, cancellationToken);
            return;
        }

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        _ = await context.SaveChangesAsync(cancellationToken);
        var channelValue = (int)channel;
        _ = await context.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO "BallotTallies" ("AgendaItemId", "Channel", "Count") VALUES ({itemId}, {channelValue}, 1)
            ON CONFLICT ("AgendaItemId", "Channel") DO UPDATE SET "Count" = "BallotTallies"."Count" + 1
            """,
            cancellationToken);
        // Always in the same order, so two ballots for the same candidates cannot wait on each other's locks.
        foreach (var optionId in chosen.Order())
        {
            _ = await context.Database.ExecuteSqlInterpolatedAsync(
                $"""
                INSERT INTO "OptionTallies" ("ItemOptionId", "Channel", "Count") VALUES ({optionId}, {channelValue}, 1)
                ON CONFLICT ("ItemOptionId", "Channel") DO UPDATE SET "Count" = "OptionTallies"."Count" + 1
                """,
                cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    private async Task IncrementTrackedAsync(Guid itemId, List<Guid> chosen, VoteChannel channel, CancellationToken cancellationToken)
    {
        var ballot = await context.BallotTallies.FirstOrDefaultAsync(t => t.AgendaItemId == itemId && t.Channel == channel, cancellationToken);
        if (ballot is null)
        {
            _ = context.BallotTallies.Add(new BallotTally { AgendaItemId = itemId, Channel = channel, Count = 1 });
        }
        else
        {
            ballot.Count++;
        }

        var tallies = await context.OptionTallies.Where(t => chosen.Contains(t.ItemOptionId) && t.Channel == channel).ToListAsync(cancellationToken);
        foreach (var optionId in chosen)
        {
            if (tallies.FirstOrDefault(t => t.ItemOptionId == optionId) is { } tally)
            {
                tally.Count++;
            }
            else
            {
                _ = context.OptionTallies.Add(new OptionTally { ItemOptionId = optionId, Channel = channel, Count = 1 });
            }
        }

        _ = await context.SaveChangesAsync(cancellationToken);
    }

    /// <summary>The chosen option ids, checked against the item: one choice for a proposal; for an election up to the
    /// number of seats of different candidates, or only the blank option.</summary>
    private static List<Guid> ValidChoice(AgendaItem item, IReadOnlyList<Guid> optionIds)
    {
        var ids = optionIds.Distinct().ToList();
        var options = item.Options.Where(o => ids.Contains(o.Id)).ToList();
        if (options.Count != ids.Count || ids.Count != optionIds.Count || ids.Count == 0)
        {
            throw new DomainValidationException(Texts.Get("Error.ChooseFromOptions"));
        }

        if (item.Kind == AgendaItemKind.Proposal)
        {
            return ids.Count == 1 ? ids : throw new DomainValidationException(Texts.Get("Error.ChooseOne"));
        }

        if (options.Any(static o => o.Role == OptionRole.Blank))
        {
            return ids.Count == 1 ? ids : throw new DomainValidationException(Texts.Get("Error.BlankNoCandidates"));
        }

        return ids.Count <= item.Seats ? ids : throw new DomainValidationException(Texts.Format("Error.TooManyCandidates", item.Seats));
    }

    private async Task<VotingCode> FindCodeAsync(string? input, CancellationToken cancellationToken)
    {
        var attempt = limiter.Reserve(AttemptKeys.For(client, "code", AddressFailures));
        var normalized = codes.Normalize(input);
        var hash = normalized is null ? null : codes.Hash(normalized);
        var code = hash is null
            ? null
            : await context.VotingCodes
                           .Include(static c => c.Uses)
                           .Include(static c => c.Meeting).ThenInclude(static m => m.Items).ThenInclude(static i => i.Options)
                           .AsSplitQuery()
                           .FirstOrDefaultAsync(c => c.Hash == hash, cancellationToken);
        if (code is null || code.Meeting.Status == MeetingStatus.Archived)
        {
            throw new ObjectNotFoundException(Texts.Get("Error.CodeUnknown"));
        }

        limiter.Release(attempt);
        return code;
    }
}
