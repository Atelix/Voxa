using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using Voxa.Abstractions.Logic;
using Voxa.Abstractions.Models;

namespace Voxa.WebApi.Controllers;

/// <summary>The club's name and brand, so the app can theme itself before anyone signs in.</summary>
[ApiController]
[AllowAnonymous]
[Route("api/club")]
public class ClubController(IClubLogic clubLogic) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ClubBrandModel>> Brand(CancellationToken cancellationToken) =>
        await clubLogic.BrandAsync(cancellationToken);

    /// <summary>
    /// The club's logo as an image. With the current version in <c>v</c> (the brand's logoUrl) browsers keep it for a
    /// year; a new logo gets a new address.
    /// </summary>
    [HttpGet("logo")]
    [Produces("image/png", "image/jpeg", "image/svg+xml", "image/webp")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status304NotModified)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Logo([FromQuery] string? v, CancellationToken cancellationToken)
    {
        var logo = await clubLogic.LogoAsync(cancellationToken);
        Response.Headers.CacheControl = v == logo.Version ? "public, max-age=31536000, immutable" : "no-cache";
        // An SVG opened on its own runs on the app's origin: no scripts, no other content, its own sandbox.
        Response.Headers.ContentSecurityPolicy = "default-src 'none'; style-src 'unsafe-inline'; sandbox";
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(logo.Data.ToArray(), logo.ContentType, lastModified: null, new EntityTagHeaderValue($"\"{logo.Version}\""));
    }
}

/// <summary>
/// Voting with a code. The code travels in the request body, never in the address, so it does not end up in proxy or
/// browser logs.
/// </summary>
[ApiController]
[AllowAnonymous]
[Route("api/ballot")]
public class BallotController(IBallotLogic ballotLogic) : ControllerBase
{
    /// <summary>The meeting and its items as this code sees them: open, voted, waiting or closed.</summary>
    [HttpPost("session")]
    public async Task<ActionResult<BallotSessionModel>> Session(BallotCodeRequest request, CancellationToken cancellationToken) =>
        await ballotLogic.SessionAsync(request, cancellationToken);

    [HttpPost("votes")]
    public async Task<IActionResult> Vote(VoteRequest request, CancellationToken cancellationToken)
    {
        await ballotLogic.VoteAsync(request, cancellationToken);
        return NoContent();
    }
}

/// <summary>The hall screen: the open item and its count, or a result the board put on screen.</summary>
[ApiController]
[AllowAnonymous]
[Route("api/screen")]
public class ScreenController(IResultLogic resultLogic) : ControllerBase
{
    [HttpGet("{meetingId:guid}")]
    public async Task<ActionResult<ScreenModel>> Get(Guid meetingId, CancellationToken cancellationToken) =>
        await resultLogic.ScreenAsync(meetingId, cancellationToken);

    /// <summary>The hall screen of one agenda item, for its slide in the meeting's presentation.</summary>
    [HttpGet("{meetingId:guid}/items/{itemId:guid}")]
    public async Task<ActionResult<ScreenItemModel>> Item(Guid meetingId, Guid itemId, CancellationToken cancellationToken) =>
        await resultLogic.ScreenItemAsync(meetingId, itemId, cancellationToken);
}

[ApiController]
[AllowAnonymous]
[Route("api/admin/session")]
public class AdminSessionController(IAdminAuthLogic authLogic) : ControllerBase
{
    [HttpGet]
    public ActionResult<AdminSessionModel> Status() => authLogic.Status();

    [HttpPost]
    public async Task<ActionResult<AdminSessionModel>> SignIn(SignInRequest request) => await authLogic.SignInAsync(request);

    [HttpDelete]
    public async Task<ActionResult<AdminSessionModel>> SignOut() => await authLogic.SignOutAsync();
}

/// <summary>
/// Errors the PWA caught in the browser. They are logged like the API's own errors, so they reach the error webhook
/// too. Open to everyone, because errors also happen for voters and before the board signs in.
/// </summary>
[ApiController]
[AllowAnonymous]
[Route("api/client-errors")]
public class ClientErrorsController(IClientErrorLogic clientErrorLogic) : ControllerBase
{
    [HttpPost]
    [RequestSizeLimit(32 * 1024)]
    public IActionResult Report(ClientErrorReportRequest request)
    {
        clientErrorLogic.Report(request);
        return NoContent();
    }
}
