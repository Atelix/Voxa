using Voxa.Abstractions.Models;

namespace Voxa.Abstractions.Logic;

/// <summary>Delivery events from the mail provider, which tell the board whether each code mail arrived.</summary>
public interface IMailEventLogic
{
    /// <summary>
    /// Checks the signature and records what the event says about the code mail it names. Safe to call more than once
    /// with the same event: a state only moves forward, so a repeated or late event changes nothing. Events for mails
    /// Voxa does not know (a test mail, an archived meeting, a mail sent again since) are ignored.
    /// </summary>
    /// <exception cref="DomainForbiddenException">No signing key is set, or the signature is wrong.</exception>
    Task HandleMailgunAsync(MailgunWebhookRequest request, CancellationToken cancellationToken);
}
