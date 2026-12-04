using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Voxa.Abstractions;
using Voxa.Abstractions.Models;
using Voxa.Logic;
using Voxa.Services;

namespace Voxa.WebApi.UnitTests.Logic;

public sealed class ClientErrorTests
{
    private const string AndroidChrome = "Mozilla/5.0 (Linux; Android 14; Pixel 8) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/141.0.0.0 Mobile Safari/537.36";

    private readonly RecordingLoggerFactory _loggers = new();
    private readonly DefaultHttpContext _http = new();
    private readonly AttemptLimiter _limiter = new(new FakeTimeProvider(new DateTimeOffset(2027, 2, 1, 9, 0, 0, TimeSpan.Zero)));

    private ClientErrorLogic Logic() => new(_loggers, new HttpContextAccessor { HttpContext = _http }, _limiter, new TestClient());

    private static ClientErrorReportRequest Report(string message = "TypeError: x is undefined") => new()
    {
        Message = message,
        Stack = "TypeError: x is undefined\n    at vote (ItemView.vue:12:3)",
        Source = "vue",
        Component = "ItemView (setup function)",
        Route = "/item/:id",
        AppVersion = "1.4.0",
    };

    [Fact]
    public void AReportIsLoggedAsAnErrorWithTheBrowserStack()
    {
        _http.Request.Headers.UserAgent = AndroidChrome;

        Logic().Report(Report());

        var entry = Assert.Single(_loggers.Entries);
        Assert.Equal(ClientErrorLogic.LogCategory, entry.Category);
        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.Equal(
            "PWA error (vue) in ItemView (setup function) on /item/:id for a voter, PWA version 1.4.0, browser Chrome 141 on Android: TypeError: x is undefined",
            entry.Message);
        var exception = Assert.IsType<PwaErrorException>(entry.Exception);
        Assert.Contains("ItemView.vue:12:3", exception.StackTrace, StringComparison.Ordinal);
    }

    [Fact]
    public void AReportFromTheSignedInBoardSaysSo()
    {
        _http.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Role, "board")], "Cookies"));

        Logic().Report(Report());

        Assert.Contains("for the board", Assert.Single(_loggers.Entries).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AClientThatKeepsReportingIsLimited()
    {
        var logic = Logic();
        for (var i = 0; i < ClientErrorLogic.ReportsPerAddress; i++)
        {
            logic.Report(Report($"Error {i}"));
        }

        _ = Assert.Throws<DomainRateLimitedException>(() => logic.Report(Report()));
        Assert.Equal(ClientErrorLogic.ReportsPerAddress, _loggers.Entries.Count);
    }

    [Fact]
    public void AReportCannotAddLinesToTheLog()
    {
        Logic().Report(new ClientErrorReportRequest { Message = "Broken\r\nfail: Voxa.Fake[0] forged", Route = "/\nforged" });

        var entry = Assert.Single(_loggers.Entries);
        Assert.DoesNotContain('\n', entry.Message);
        Assert.DoesNotContain('\r', entry.Message);
        Assert.Equal("Broken fail: Voxa.Fake[0] forged", entry.Exception?.Message);
    }

    [Theory]
    [InlineData(AndroidChrome, "Chrome 141 on Android")]
    [InlineData("Mozilla/5.0 (iPhone; CPU iPhone OS 18_1 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.1 Mobile/15E148 Safari/604.1", "Safari 18.1 on iOS")]
    [InlineData("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/141.0.0.0 Safari/537.36 Edg/141.0.0.0", "Edge 141 on Windows")]
    [InlineData("Mozilla/5.0 (Macintosh; Intel Mac OS X 14.6; rv:133.0) Gecko/20100101 Firefox/133.0", "Firefox 133 on macOS")]
    [InlineData("", "unknown")]
    public void DescribeBrowser_GivesNameVersionAndSystemOnly(string userAgent, string expected)
        => Assert.Equal(expected, ClientErrorLogic.DescribeBrowser(userAgent));

    private sealed record Entry(string Category, LogLevel Level, string Message, Exception? Exception);

    private sealed class RecordingLoggerFactory : ILoggerFactory
    {
        public List<Entry> Entries { get; } = [];

        public ILogger CreateLogger(string categoryName) => new RecordingLogger(categoryName, Entries);

        public void AddProvider(ILoggerProvider provider)
        {
        }

        public void Dispose()
        {
        }
    }

    private sealed class RecordingLogger(string category, List<Entry> entries) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            => entries.Add(new Entry(category, logLevel, formatter(state, exception), exception));
    }
}
