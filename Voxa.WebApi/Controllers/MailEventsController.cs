using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Voxa.Abstractions.Logic;
using Voxa.Abstractions.Models;

namespace Voxa.WebApi.Controllers;

/// <summary>
/// Delivery events from Mailgun (Sending, Webhooks: delivered, permanent failure, temporary failure). Mailgun signs
/// each event with the webhook signing key; an unsigned or wrongly signed event gets 403. Every signed event gets 200,
/// also one for a mail Voxa does not know, so Mailgun does not keep retrying it. Not part of the PWA's API client.
/// </summary>
[ApiController]
[AllowAnonymous]
[ApiExplorerSettings(IgnoreApi = true)]
[Route("api/mail")]
public class MailEventsController(IMailEventLogic mailEventLogic) : ControllerBase
{
    [HttpPost("mailgun")]
    [RequestSizeLimit(256_000)]
    [Consumes("application/json")]
    public async Task<IActionResult> Mailgun(MailgunWebhookRequest request, CancellationToken cancellationToken)
    {
        await mailEventLogic.HandleMailgunAsync(request, cancellationToken);
        return Ok();
    }
}
