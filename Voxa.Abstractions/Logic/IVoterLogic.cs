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

    /// <summary>The meetings the import API can send a member list to, soonest first.</summary>
    Task<IReadOnlyList<ImportMeetingModel>> ImportTargetsAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Takes the member list a member administration sends. Until the first code is sent it replaces the voter list;
    /// after that it only adds members whose name is not on the list yet, so a later push never takes away a code's voter.
    /// </summary>
    /// <exception cref="ObjectNotFoundException">The meeting does not exist.</exception>
    /// <exception cref="DomainConflictException">The meeting is archived.</exception>
    /// <exception cref="DomainValidationException">Replacing, and no member is entitled to vote.</exception>
    Task<VoterImportResultModel> ImportMembersAsync(Guid meetingId, MemberImportRequest request, CancellationToken cancellationToken);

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
    /// </summary>
    /// <exception cref="DomainValidationException">No address to mail to, or the provider refused the mail; the member is not signed in then.</exception>
    Task<CheckInResultModel> CheckInAsync(Guid voterId, CheckInRequest request, CancellationToken cancellationToken);

    /// <summary>Creates a code on a paper slip for that many voters without an address who have no code yet.</summary>
    Task<PaperCodesModel> CreatePaperCodesAsync(Guid meetingId, PaperCodesRequest request, CancellationToken cancellationToken);

    /// <summary>Sends an example code mail with a code that does not work.</summary>
    Task SendTestMailAsync(Guid meetingId, TestMailRequest request, CancellationToken cancellationToken);
}
