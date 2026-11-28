namespace Voxa.Persistence.Entity;

/// <summary>
/// A member entitled to vote at a meeting, imported from the member list. Used only to send codes; it carries no code
/// and is deleted when the meeting is archived.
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
    /// What the mail provider reported about this voter's code mail. It belongs to the address, so voters who share an
    /// address share it. Only the latest state is kept, without a time, so it says nothing about the order of sending.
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

    /// <summary>The provider gave up: a bounce, an unknown address or a refused message. The code can be sent again.</summary>
    Failed = 4,
}
