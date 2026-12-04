using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Voxa.Abstractions.Logic;
using Voxa.Abstractions.Models;
using Voxa.Abstractions.Services;
using Voxa.Services;

namespace Voxa.Logic;

/// <summary>
/// Writes errors from the PWA to the server's loggers under <see cref="LogCategory"/>, so they reach the error webhook
/// like the API's own errors. Open to everyone, because voters have no account; a per-client limit stops a broken or
/// hostile page from flooding the logs.
/// </summary>
public sealed partial class ClientErrorLogic(
    ILoggerFactory loggerFactory,
    IHttpContextAccessor accessor,
    IAttemptLimiter limiter,
    IClientIdentity client) : IClientErrorLogic
{
    /// <summary>The log category of PWA errors, so they are recognisable in the error webhook.</summary>
    public const string LogCategory = "Voxa.PWA";

    /// <summary>
    /// Reports one address may send per <see cref="AttemptLimiter.Window"/>. The PWA sends each distinct error once per
    /// page load and at most ten, so a hall full of phones on one network stays well under twice this.
    /// </summary>
    public const int ReportsPerAddress = 30;

    /// <summary>Browser tokens, most specific first: Edge, Opera and Samsung Internet also say Chrome.</summary>
    private static readonly string[] s_browserTokens = ["Edg", "EdgA", "EdgiOS", "OPR", "SamsungBrowser", "FxiOS", "Firefox", "CriOS", "Chrome"];

    private readonly ILogger _logger = loggerFactory.CreateLogger(LogCategory);

    public void Report(ClientErrorReportRequest report)
    {
        ArgumentNullException.ThrowIfNull(report);
        // Every report counts; none is released, so this is a plain rate limit.
        _ = limiter.Reserve(AttemptKeys.For(client, "client-errors", ReportsPerAddress));

        var context = accessor.HttpContext;
        var board = context?.User.Identity?.IsAuthenticated == true;
        _logger.LogError(
            new PwaErrorException(report.Message, report.Stack),
            "PWA error ({Source}) in {Component} on {Route} for {User}, PWA version {AppVersion}, browser {Browser}: {ErrorMessage}",
            report.Source ?? "unknown",
            report.Component ?? "-",
            report.Route ?? "-",
            board ? "the board" : "a voter",
            report.AppVersion ?? "unknown",
            DescribeBrowser(context?.Request.Headers.UserAgent.ToString() ?? string.Empty),
            report.Message);
    }

    /// <summary>
    /// The browser's name and major version and the operating system's name, such as <c>Chrome 141 on Android</c>.
    /// The full user agent is not logged, because it holds enough detail to recognise a device.
    /// </summary>
    public static string DescribeBrowser(string userAgent)
    {
        ArgumentNullException.ThrowIfNull(userAgent);
        var match = Browser().Matches(userAgent).MinBy(static m => Array.IndexOf(s_browserTokens, m.Groups["name"].Value));
        var browser = match is not null
            ? $"{BrowserName(match.Groups["name"].Value)} {match.Groups["version"].Value}"
            : SafariVersion().Match(userAgent) is { Success: true } safari && userAgent.Contains("Safari/", StringComparison.Ordinal)
                ? $"Safari {safari.Groups["version"].Value}"
                : "unknown";
        var system = OperatingSystemName(userAgent);
        return system is null ? browser : $"{browser} on {system}";
    }

    private static string BrowserName(string token) => token switch
    {
        "Edg" or "EdgA" or "EdgiOS" => "Edge",
        "OPR" => "Opera",
        "SamsungBrowser" => "Samsung Internet",
        "Firefox" or "FxiOS" => "Firefox",
        _ => "Chrome",
    };

    private static string? OperatingSystemName(string userAgent)
    {
        if (userAgent.Contains("Android", StringComparison.Ordinal))
        {
            return "Android";
        }

        if (userAgent.Contains("iPhone", StringComparison.Ordinal) || userAgent.Contains("iPad", StringComparison.Ordinal))
        {
            return "iOS";
        }

        if (userAgent.Contains("Windows", StringComparison.Ordinal))
        {
            return "Windows";
        }

        if (userAgent.Contains("Mac OS X", StringComparison.Ordinal))
        {
            return "macOS";
        }

        if (userAgent.Contains("CrOS", StringComparison.Ordinal))
        {
            return "ChromeOS";
        }

        return userAgent.Contains("Linux", StringComparison.Ordinal) ? "Linux" : null;
    }

    [GeneratedRegex(@"\b(?<name>EdgA|EdgiOS|Edg|OPR|SamsungBrowser|Firefox|FxiOS|CriOS|Chrome)/(?<version>\d{1,4})")]
    private static partial Regex Browser();

    [GeneratedRegex(@"\bVersion/(?<version>\d{1,4}(?:\.\d{1,4})?)")]
    private static partial Regex SafariVersion();
}
