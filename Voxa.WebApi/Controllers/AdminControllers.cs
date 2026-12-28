using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Voxa.Abstractions.Logic;
using Voxa.Abstractions.Models;
using Voxa.Logic;

namespace Voxa.WebApi.Controllers;

[ApiController]
[Authorize(Roles = AdminAuthLogic.Role)]
[Route("api/admin/club")]
public class AdminClubController(IClubLogic clubLogic) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ClubSettingsModel>> Get(CancellationToken cancellationToken) => await clubLogic.GetAsync(cancellationToken);

    [HttpPut]
    public async Task<ActionResult<ClubSettingsModel>> Update(ClubSettingsRequest request, CancellationToken cancellationToken) =>
        await clubLogic.UpdateAsync(request, cancellationToken);

    /// <summary>Replaces the logo: a PNG, JPEG, SVG or WebP file of at most 700 kB, as multipart form field <c>file</c>.</summary>
    [HttpPut("logo")]
    [RequestSizeLimit(1_000_000)]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<ClubSettingsModel>> SetLogo(IFormFile file, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(file);
        using var data = new MemoryStream();
        await file.CopyToAsync(data, cancellationToken);
        return await clubLogic.SetLogoAsync(file.ContentType, data.ToArray(), cancellationToken);
    }

    [HttpDelete("logo")]
    public async Task<ActionResult<ClubSettingsModel>> DeleteLogo(CancellationToken cancellationToken) => await clubLogic.DeleteLogoAsync(cancellationToken);
}

[ApiController]
[Authorize(Roles = AdminAuthLogic.Role)]
[Route("api/admin/meetings")]
public class AdminMeetingsController(IMeetingLogic meetingLogic, IAgendaLogic agendaLogic, IResultLogic resultLogic) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<MeetingSummaryModel>>> List(CancellationToken cancellationToken) =>
        Ok(await meetingLogic.ListAsync(cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<MeetingModel>> Get(Guid id, CancellationToken cancellationToken) => await meetingLogic.GetAsync(id, cancellationToken);

    [HttpPost]
    public async Task<ActionResult<MeetingModel>> Create(MeetingRequest request, CancellationToken cancellationToken)
    {
        var meeting = await meetingLogic.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = meeting.Id }, meeting);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<MeetingModel>> Update(Guid id, MeetingRequest request, CancellationToken cancellationToken) =>
        await meetingLogic.UpdateAsync(id, request, cancellationToken);

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await meetingLogic.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>A new draft with the same agenda, a year later.</summary>
    [HttpPost("{id:guid}/copy")]
    public async Task<ActionResult<MeetingModel>> Copy(Guid id, CancellationToken cancellationToken) => await meetingLogic.CopyAsync(id, cancellationToken);

    /// <summary>Closes every item and deletes the codes and the voter list; only the totals remain.</summary>
    [HttpPost("{id:guid}/archive")]
    public async Task<ActionResult<MeetingModel>> Archive(Guid id, CancellationToken cancellationToken) => await meetingLogic.ArchiveAsync(id, cancellationToken);

    [HttpPost("{id:guid}/items")]
    public async Task<ActionResult<AgendaItemModel>> AddItem(Guid id, AgendaItemRequest request, CancellationToken cancellationToken) =>
        await agendaLogic.AddAsync(id, request, cancellationToken);

    [HttpPut("{id:guid}/items/order")]
    public async Task<ActionResult<IReadOnlyList<AgendaItemModel>>> Reorder(Guid id, ItemOrderRequest request, CancellationToken cancellationToken) =>
        Ok(await agendaLogic.ReorderAsync(id, request, cancellationToken));

    /// <summary>Turnout per item; results only for closed items.</summary>
    [HttpGet("{id:guid}/live")]
    public async Task<ActionResult<LiveModel>> Live(Guid id, CancellationToken cancellationToken) => await resultLogic.LiveAsync(id, cancellationToken);

    [HttpPut("{id:guid}/screen")]
    public async Task<IActionResult> Screen(Guid id, ScreenRequest request, CancellationToken cancellationToken)
    {
        await resultLogic.SetScreenAsync(id, request, cancellationToken);
        return NoContent();
    }
}

[ApiController]
[Authorize(Roles = AdminAuthLogic.Role)]
[Route("api/admin/items")]
public class AdminItemsController(IAgendaLogic agendaLogic, IResultLogic resultLogic) : ControllerBase
{
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<AgendaItemModel>> Update(Guid id, AgendaItemRequest request, CancellationToken cancellationToken) =>
        await agendaLogic.UpdateAsync(id, request, cancellationToken);

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await agendaLogic.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/open")]
    public async Task<ActionResult<AgendaItemModel>> Open(Guid id, CancellationToken cancellationToken) => await agendaLogic.OpenAsync(id, cancellationToken);

    [HttpPost("{id:guid}/close")]
    public async Task<ActionResult<AgendaItemModel>> Close(Guid id, CancellationToken cancellationToken) => await agendaLogic.CloseAsync(id, cancellationToken);

    /// <summary>The result of a closed item. 403 while the item is still open or waiting.</summary>
    [HttpGet("{id:guid}/result")]
    public async Task<ActionResult<ResultModel>> Result(Guid id, CancellationToken cancellationToken) => await resultLogic.ResultAsync(id, cancellationToken);

    [HttpPut("{id:guid}/paper")]
    public async Task<ActionResult<ResultModel>> Paper(Guid id, PaperVotesRequest request, CancellationToken cancellationToken) =>
        await resultLogic.SetPaperVotesAsync(id, request, cancellationToken);
}

[ApiController]
[Authorize(Roles = AdminAuthLogic.Role)]
[Route("api/admin/meetings/{meetingId:guid}/voters")]
public class AdminVotersController(IVoterLogic voterLogic) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<VoterListModel>> List(Guid meetingId, CancellationToken cancellationToken) => await voterLogic.ListAsync(meetingId, cancellationToken);

    [HttpPost("import")]
    [RequestSizeLimit(4_000_000)]
    public async Task<ActionResult<VoterImportResultModel>> Import(Guid meetingId, VoterImportRequest request, CancellationToken cancellationToken) =>
        await voterLogic.ImportAsync(meetingId, request, cancellationToken);

    [HttpPost]
    public async Task<ActionResult<VoterModel>> Add(Guid meetingId, VoterRequest request, CancellationToken cancellationToken) =>
        await voterLogic.AddAsync(meetingId, request, cancellationToken);

    [HttpDelete("{voterId:guid}")]
    public async Task<IActionResult> Delete(Guid voterId, CancellationToken cancellationToken)
    {
        await voterLogic.DeleteAsync(voterId, cancellationToken);
        return NoContent();
    }

    [HttpPost("send")]
    public async Task<ActionResult<SendCodesResultModel>> Send(Guid meetingId, CancellationToken cancellationToken) =>
        await voterLogic.SendCodesAsync(meetingId, cancellationToken);

    /// <summary>Replaces a member's code by mail or on paper; the old code stops working.</summary>
    [HttpPost("{voterId:guid}/reset-code")]
    public async Task<ActionResult<ResetCodeResultModel>> ResetCode(Guid voterId, ResetCodeRequest request, CancellationToken cancellationToken) =>
        await voterLogic.ResetCodeAsync(voterId, request, cancellationToken);

    /// <summary>Signs a member in at the door; a member without a code gets one now, by mail or on paper.</summary>
    [HttpPost("{voterId:guid}/check-in")]
    public async Task<ActionResult<CheckInResultModel>> CheckIn(Guid voterId, CheckInRequest request, CancellationToken cancellationToken) =>
        await voterLogic.CheckInAsync(voterId, request, cancellationToken);

    /// <summary>Records or takes back a proxy: another member votes for this one and holds their code.</summary>
    [HttpPut("{voterId:guid}/proxy")]
    public async Task<ActionResult<ProxyResultModel>> Proxy(Guid voterId, ProxyRequest request, CancellationToken cancellationToken) =>
        await voterLogic.SetProxyAsync(voterId, request, cancellationToken);

    /// <summary>Codes for paper slips, shown once.</summary>
    [HttpPost("paper")]
    public async Task<ActionResult<PaperCodesModel>> Paper(Guid meetingId, PaperCodesRequest request, CancellationToken cancellationToken) =>
        await voterLogic.CreatePaperCodesAsync(meetingId, request, cancellationToken);

    [HttpPost("test")]
    public async Task<IActionResult> Test(Guid meetingId, TestMailRequest request, CancellationToken cancellationToken)
    {
        await voterLogic.SendTestMailAsync(meetingId, request, cancellationToken);
        return NoContent();
    }
}

[ApiController]
[Authorize(Roles = AdminAuthLogic.Role)]
[Route("api/admin/data")]
public class AdminDataController(IMeetingLogic meetingLogic, ITrialLogic trialLogic) : ControllerBase
{
    /// <summary>The totals of every meeting, to keep before the data is wiped.</summary>
    [HttpGet("export")]
    public async Task<ActionResult<ExportModel>> Export(CancellationToken cancellationToken) => await meetingLogic.ExportAsync(cancellationToken);

    /// <summary>Deletes every meeting, code, voter and total. The club settings stay.</summary>
    [HttpPost("wipe")]
    public async Task<IActionResult> Wipe(WipeRequest request, CancellationToken cancellationToken)
    {
        await meetingLogic.WipeAsync(request, cancellationToken);
        return NoContent();
    }

    /// <summary>Trial setup only: a demo meeting whose codes go to the test mailbox.</summary>
    [HttpPost("demo")]
    public async Task<ActionResult<MeetingModel>> Demo(CancellationToken cancellationToken) => await trialLogic.CreateDemoAsync(cancellationToken);

    /// <summary>Trial setup only: the mails in the test mailbox, newest first.</summary>
    [HttpGet("outbox")]
    public ActionResult<IReadOnlyList<OutboxMailModel>> Outbox() => Ok(trialLogic.Outbox());
}
