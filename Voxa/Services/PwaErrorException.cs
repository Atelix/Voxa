namespace Voxa.Services;

/// <summary>
/// Carries an error the PWA reported, with the browser's stack trace, so loggers show it like a server exception. It is
/// never thrown.
/// </summary>
public sealed class PwaErrorException : Exception
{
    private readonly string? _clientStack;

    public PwaErrorException()
    {
    }

    public PwaErrorException(string message) : base(message)
    {
    }

    public PwaErrorException(string message, Exception innerException) : base(message, innerException)
    {
    }

    public PwaErrorException(string message, string? clientStack) : base(message) => _clientStack = clientStack;

    /// <summary>The JavaScript stack trace from the browser; this exception is never thrown, so it has no server stack.</summary>
    public override string? StackTrace => _clientStack;
}
