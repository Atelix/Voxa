using Voxa.Abstractions.Models;

namespace Voxa.Abstractions.Logic;

/// <summary>The voters of a meeting and their codes.</summary>
public interface IVoterLogic
{
    Task<VoterListModel> ListAsync(Guid meetingId, CancellationToken cancellationToken);

    /// <summary>Replaces the voter list with the members in a CSV export (from a member administration or a spreadsheet).</summary>
    /// <exception cref="DomainValidationException">The CSV has no name column, or no rows.</exception>
    /// <exception cref="DomainConflictException">Codes have already been sent; add members one by one instead.</exception>
    Task<VoterImportResultModel> ImportAsync(Guid meetingId, VoterImportRequest request, CancellationToken cancellationToken);

    Task<VoterModel> AddAsync(Guid meetingId, VoterRequest request, CancellationToken cancellationToken);

    /// <exception cref="DomainConflictException">This voter already received a code.</exception>
    Task DeleteAsync(Guid voterId, CancellationToken cancellationToken);

    /// <summary>
    /// Creates a code for every voter with an address who has none yet and mails it. Only the hash is stored, linked
    /// to the voter like a password.
    /// </summary>
    Task<SendCodesResultModel> SendCodesAsync(Guid meetingId, CancellationToken cancellationToken);

    /// <summary>
    /// Replaces a member's code with a new one, by mail or on paper; the old code stops working at once and the items
    /// it voted on stay voted. When the member's code mail did not arrive, a reset by mail covers everyone in that mail
    /// (a shared address). Every reset is counted on the meeting.
    /// </summary>
    /// <exception cref="DomainConflictException">The member has no code linked to them yet.</exception>
    /// <exception cref="DomainValidationException">No address to mail to, or the provider refused the mail.</exception>
    Task<ResetCodeResultModel> ResetCodeAsync(Guid voterId, ResetCodeRequest request, CancellationToken cancellationToken);

    /// <summary>
    /// Signs a member in at the door as present. A member without a code gets one now, mailed or on paper, so codes can
    /// go only to the members who came; a member who already has a code keeps it. Signing in again changes nothing.
    /// Members this one votes for by proxy who have no code yet get theirs now too, in the same mail or on paper.
    /// </summary>
    /// <exception cref="DomainConflictException">Another member votes for this one by proxy.</exception>
    /// <exception cref="DomainValidationException">No address to mail to, or the provider refused the mail; the member is not signed in then.</exception>
    Task<CheckInResultModel> CheckInAsync(Guid voterId, CheckInRequest request, CancellationToken cancellationToken);

    /// <summary>
    /// Records or takes back a proxy (volmacht): <paramref name="voterId"/> votes through another member of the meeting.
    /// A code the member already has is replaced and goes to whoever votes now; see <see cref="ProxyRequest"/>.
    /// </summary>
    /// <exception cref="DomainValidationException">Proxy voting is off, the holder is not allowed to take it (own proxy, chain or limit), or the mail could not go out.</exception>
    Task<ProxyResultModel> SetProxyAsync(Guid voterId, ProxyRequest request, CancellationToken cancellationToken);

    /// <summary>Creates a code on a paper slip for that many voters without an address who have no code yet.</summary>
    Task<PaperCodesModel> CreatePaperCodesAsync(Guid meetingId, PaperCodesRequest request, CancellationToken cancellationToken);

    /// <summary>Sends an example code mail with a code that does not work.</summary>
    Task SendTestMailAsync(Guid meetingId, TestMailRequest request, CancellationToken cancellationToken);
}
