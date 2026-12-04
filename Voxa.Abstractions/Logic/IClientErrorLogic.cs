using Voxa.Abstractions.Models;

namespace Voxa.Abstractions.Logic;

/// <summary>Errors the PWA caught in the browser, written to the server's error loggers next to the API's own errors.</summary>
public interface IClientErrorLogic
{
    /// <summary>Logs the report as an error, with the browser's name and whether the board was signed in.</summary>
    /// <exception cref="DomainRateLimitedException">This client sent too many reports recently.</exception>
    void Report(ClientErrorReportRequest report);
}
