using System.ComponentModel.DataAnnotations;
using Voxa.Persistence.Entity;

namespace Voxa.Abstractions.Models;

public sealed record VoterModel
{
    public required Guid Id { get; init; }

    public required string Name { get; init; }

    public required string? Email { get; init; }

    public required string? GuardianName { get; init; }

    public required bool CodeSent { get; init; }

    /// <summary>Signed in at the door as present.</summary>
    public required bool CheckedIn { get; init; }

    /// <summary>What the mail provider reported about the code mail.</summary>
    public required MailDelivery MailDelivery { get; init; }

    /// <summary>Why the code mail could not be delivered, when <see cref="MailDelivery"/> is Failed.</summary>
    public required string? MailError { get; init; }

    /// <summary>
    /// The agenda items this member's code has voted on (with an earlier code too, after a reset). It says that the
    /// member voted, never what.
    /// </summary>
    public required IReadOnlyList<Guid> VotedItemIds { get; init; }

    /// <summary>The member who votes for this one by proxy and holds their code, or null.</summary>
    public required Guid? ProxyHolderId { get; init; }
}

public sealed record VoterListModel
{
    public required int Total { get; init; }

    public required int ViaGuardian { get; init; }

    public required int WithoutEmail { get; init; }

    public required int CodesSent { get; init; }

    /// <summary>Members signed in at the door as present.</summary>
    public required int CheckedIn { get; init; }

    /// <summary>
    /// True when delivery is reported: Mailgun with a webhook signing key, or the test mailbox. Otherwise every mailed
    /// code stays at Sent.
    /// </summary>
    public required bool DeliveryTracking { get; init; }

    /// <summary>Voters whose code mail could not be delivered and can be sent again.</summary>
    public required int Undelivered { get; init; }

    /// <summary>How many times a member's code was reset; each reset made the old code invalid.</summary>
    public required int CodesReset { get; init; }

    /// <summary>Members who vote through another member by proxy.</summary>
    public required int Proxies { get; init; }

    /// <summary>How many other members one member may vote for by proxy (club setting); 0 when proxy voting is off.</summary>
    public required int ProxyMaxPerHolder { get; init; }

    public required IReadOnlyList<VoterModel> Voters { get; init; }
}

public sealed class VoterImportRequest
{
    /// <summary>The member list as CSV text (comma or semicolon), with a header row. See docs/voxa.md.</summary>
    [Required]
    [StringLength(2_000_000)]
    public required string Csv { get; init; }
}

/// <summary>What an import did with the voter list, which it replaced.</summary>
public sealed record VoterImportResultModel
{
    /// <summary>Voters put on the list.</summary>
    public required int Imported { get; init; }

    public required int ViaGuardian { get; init; }

    public required int WithoutEmail { get; init; }

    /// <summary>Rows that were left out, such as suspended members, with the reason.</summary>
    public required IReadOnlyList<string> Skipped { get; init; }
}

public sealed class VoterRequest
{
    [Required]
    [StringLength(200)]
    public required string Name { get; init; }

    [StringLength(320)]
    [EmailAddress]
    public string? Email { get; init; }

    [StringLength(200)]
    public string? GuardianName { get; init; }
}

public sealed record SendCodesResultModel
{
    public required int Sent { get; init; }

    public required int Failed { get; init; }

    /// <summary>Voters without an e-mail address; they need a paper code.</summary>
    public required int WithoutEmail { get; init; }
}

/// <summary>How a reset code reaches the member.</summary>
public enum CodeResetMethod
{
    /// <summary>By mail, to the address on the list or a corrected one.</summary>
    Mail = 0,

    /// <summary>On a paper slip: the code is shown once to print or hand over.</summary>
    Paper = 1,
}

/// <summary>Replaces a member's code with a new one; the old code stops working.</summary>
public sealed class ResetCodeRequest
{
    public CodeResetMethod Method { get; init; }

    /// <summary>With <see cref="CodeResetMethod.Mail"/>: a corrected address. Empty: the address on the list.</summary>
    [StringLength(320)]
    [EmailAddress]
    public string? Email { get; init; }
}

public sealed record ResetCodeResultModel
{
    /// <summary>The members whose code was reset: the member, and with a mail that did not arrive, everyone in it.</summary>
    public required IReadOnlyList<VoterModel> Voters { get; init; }

    /// <summary>With <see cref="CodeResetMethod.Paper"/>: the new code, shown once and stored only as a hash.</summary>
    public required string? PaperCode { get; init; }
}

/// <summary>Signs a member in at the door; a member without a code gets one now, by mail or on paper.</summary>
public sealed class CheckInRequest
{
    /// <summary>How the code reaches a member who has none yet. Ignored when the member already has a code.</summary>
    public CodeResetMethod Method { get; init; }

    /// <summary>With <see cref="CodeResetMethod.Mail"/>: a corrected address. Empty: the address on the list.</summary>
    [StringLength(320)]
    [EmailAddress]
    public string? Email { get; init; }
}

public sealed record CheckInResultModel
{
    public required VoterModel Voter { get; init; }

    /// <summary>True when the member got a code now; false when they already had one (sent before the meeting).</summary>
    public required bool CodeIssued { get; init; }

    /// <summary>With <see cref="CodeResetMethod.Paper"/>: the new code, shown once and stored only as a hash.</summary>
    public required string? PaperCode { get; init; }

    /// <summary>
    /// The members this one votes for by proxy who got their code now, in the same mail or on paper with this
    /// member's.
    /// </summary>
    public required IReadOnlyList<ProxyCodeModel> Proxies { get; init; }
}

/// <summary>A code issued for a member who votes by proxy; it went to the member who holds the proxy.</summary>
public sealed record ProxyCodeModel
{
    public required VoterModel Voter { get; init; }

    /// <summary>On paper: the code, shown once and stored only as a hash. By mail: null.</summary>
    public required string? PaperCode { get; init; }
}

/// <summary>
/// Records or takes back a proxy (volmacht): another member of the meeting votes for this one. When this member
/// already has a code, it is replaced and the new one goes to whoever votes now (the holder, or the member again when
/// the proxy is taken back), by mail or on paper; the old code stops working and the items it voted on stay voted.
/// </summary>
public sealed class ProxyRequest
{
    /// <summary>The member who will vote for this one. Empty: the member votes again themselves.</summary>
    public Guid? HolderId { get; init; }

    /// <summary>How a code that already exists reaches whoever votes now. Ignored while the member has no code.</summary>
    public CodeResetMethod Method { get; init; }

    /// <summary>With <see cref="CodeResetMethod.Mail"/>: another address. Empty: the address on the list.</summary>
    [StringLength(320)]
    [EmailAddress]
    public string? Email { get; init; }
}

public sealed record ProxyResultModel
{
    public required VoterModel Voter { get; init; }

    /// <summary>With <see cref="CodeResetMethod.Paper"/> and a code that moved: the new code, shown once.</summary>
    public required string? PaperCode { get; init; }
}

public sealed class PaperCodesRequest
{
    [Range(1, 500)]
    public int Count { get; init; }
}

/// <summary>Fresh codes for paper slips, one per member. They are shown once and stored only as hashes.</summary>
public sealed record PaperCodesModel
{
    public required IReadOnlyList<PaperCodeModel> Codes { get; init; }
}

public sealed record PaperCodeModel
{
    /// <summary>The member the slip is for.</summary>
    public required string Name { get; init; }

    public required string Code { get; init; }
}

public sealed class TestMailRequest
{
    [Required]
    [EmailAddress]
    [StringLength(320)]
    public required string Email { get; init; }
}

public sealed record OutboxMailModel
{
    public required string To { get; init; }

    public required string Subject { get; init; }

    public required string Text { get; init; }

    public required DateTime SentAt { get; init; }
}
