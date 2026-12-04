using System.ComponentModel.DataAnnotations;

namespace Voxa.Abstractions.Models;

/// <summary>
/// An error the PWA caught in the browser. Every field is capped so a report cannot flood the logs or the error webhook.
/// </summary>
public sealed class ClientErrorReportRequest
{
    public const int MessageMaxLength = 1000;
    public const int StackMaxLength = 8000;

    [Required]
    [StringLength(MessageMaxLength)]
    public required string Message { get; init; }

    /// <summary>The JavaScript stack trace, when the browser provided one.</summary>
    [StringLength(StackMaxLength)]
    public string? Stack { get; init; }

    /// <summary>Where the PWA caught it: <c>vue</c> (component error), <c>window</c> (uncaught error) or <c>promise</c> (unhandled rejection).</summary>
    [StringLength(20)]
    public string? Source { get; init; }

    /// <summary>The Vue component and lifecycle hook that raised it, for <c>vue</c> errors.</summary>
    [StringLength(200)]
    public string? Component { get; init; }

    /// <summary>The route pattern that was open (such as <c>/item/:id</c>), never the address itself.</summary>
    [StringLength(500)]
    public string? Route { get; init; }

    [StringLength(100)]
    public string? AppVersion { get; init; }
}
