namespace Voxa.Persistence.Entity;

/// <summary>
/// A voting code, stored only as a keyed hash, like a password. Its member's <see cref="Voter"/> points to it, so the
/// board can reset it; a reset replaces the hash and keeps the uses, so the member cannot vote twice. No vote refers
/// to a code: votes are counters.
/// </summary>
public class VotingCode
{
    public Guid Id { get; set; }

    public Guid MeetingId { get; set; }

    public Meeting Meeting { get; set; } = null!;

    public required string Hash { get; set; }

    public ICollection<CodeUse> Uses { get; set; } = [];
}

/// <summary>The "used" flag of a code on one agenda item: it voted there. It does not say what it voted.</summary>
public class CodeUse
{
    public Guid VotingCodeId { get; set; }

    public VotingCode VotingCode { get; set; } = null!;

    public Guid AgendaItemId { get; set; }
}
