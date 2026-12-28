namespace Voxa.Persistence.Entity;

/// <summary>
/// A member entitled to vote at a meeting, imported from the member list. It points to the member's code, which is
/// stored only as a keyed hash (like a password), so the board can replace a lost code and the old one stops working.
/// It is deleted, with the codes, when the meeting is archived.
/// </summary>
public class Voter
{
    public Guid Id { get; set; }

    public Guid MeetingId { get; set; }

    public Meeting Meeting { get; set; } = null!;

    public required string Name { get; set; }

    /// <summary>Where the code goes: the member's address, or the parent's or guardian's for a minor.</summary>
    public string? Email { get; set; }

    /// <summary>The name of the parent or guardian who receives the code for a minor.</summary>
    public string? GuardianName { get; set; }

    public bool CodeSent { get; set; }

    /// <summary>
    /// Signed in at the door: the board marked the member present at the meeting. Deleted with the voter when the
    /// meeting is archived.
    /// </summary>
    public bool CheckedIn { get; set; }

    /// <summary>The member's code (its hash). Empty for codes issued before codes were linked to members.</summary>
    public Guid? VotingCodeId { get; set; }

    public VotingCode? VotingCode { get; set; }

    /// <summary>
    /// The member who votes for this one by proxy (volmacht), recorded by the board from the member's written proxy.
    /// This member's code goes to that member, with their own, and this member cannot vote while the proxy stands.
    /// </summary>
    public Guid? ProxyHolderId { get; set; }

    public Voter? ProxyHolder { get; set; }

    /// <summary>The members this one votes for by proxy.</summary>
    public ICollection<Voter> Proxies { get; set; } = [];

    /// <summary>
    /// What the mail provider reported about this voter's code mail. It belongs to the address, so voters who share an
    /// address share it. Only the latest state is kept.
    /// </summary>
    public MailDelivery MailDelivery { get; set; }

    /// <summary>
    /// A random reference that goes with the code mail to the mail provider and comes back in its delivery events. It
    /// names the mail, not the code, and is replaced when the mail is sent again.
    /// </summary>
    public Guid? MailReference { get; set; }

    /// <summary>Why the provider could not deliver the mail, as it reported it.</summary>
    public string? MailError { get; set; }
}

/// <summary>Where a voter's code mail is, as far as the mail provider knows.</summary>
public enum MailDelivery
{
    /// <summary>No code mail: none sent yet, or the code was on paper.</summary>
    None = 0,

    /// <summary>Handed to the mail provider; no event yet.</summary>
    Sent = 1,

    /// <summary>The receiving server refused it for now; the provider tries again.</summary>
    Deferred = 2,

    /// <summary>The receiving server accepted it.</summary>
    Delivered = 3,

    /// <summary>The provider gave up: a bounce, an unknown address or a refused message. The board can reset the code.</summary>
    Failed = 4,
}
