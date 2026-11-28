using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Time.Testing;
using Voxa.Abstractions;
using Voxa.Abstractions.Services;
using Voxa.Services;

namespace Voxa.WebApi.UnitTests.Logic;

public sealed class RateLimitTests
{
    private static readonly DateTimeOffset s_now = new(2027, 2, 1, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task ParallelAttemptsGetNoMoreTriesThanTheLimit()
    {
        var limiter = new AttemptLimiter(new FakeTimeProvider(s_now));
        AttemptKey[] keys = [new("code:address:192.0.2.1", 60)];
        using var start = new ManualResetEventSlim();
        var allowed = 0;

        var tasks = new Task[500];
        for (var i = 0; i < tasks.Length; i++)
        {
            tasks[i] = Task.Run(() =>
        {
            start.Wait();
            try
            {
                _ = limiter.Reserve(keys);
                _ = Interlocked.Increment(ref allowed);
            }
            catch (DomainRateLimitedException)
            {
            }
        });
        }

        start.Set();
        await Task.WhenAll(tasks);

        Assert.Equal(60, allowed);
    }

    [Fact]
    public void AReleasedAttemptNoLongerCountsAndOthersExpireAfterTheWindow()
    {
        var time = new FakeTimeProvider(s_now);
        var limiter = new AttemptLimiter(time);
        AttemptKey[] keys = [new("admin:address:192.0.2.1", 2)];

        limiter.Release(limiter.Reserve(keys));
        _ = limiter.Reserve(keys);
        _ = limiter.Reserve(keys);
        var limited = Assert.Throws<DomainRateLimitedException>(() => limiter.Reserve(keys));
        Assert.Equal(AttemptLimiter.Window, limited.RetryAfter);

        time.Advance(AttemptLimiter.Window);
        _ = limiter.Reserve(keys);
    }

    [Fact]
    public void ABlockedKeyDoesNotCountTheOtherKeys()
    {
        var limiter = new AttemptLimiter(new FakeTimeProvider(s_now));
        AttemptKey address = new("admin:address:192.0.2.1", 1);
        AttemptKey total = new("admin:all", 3);

        _ = limiter.Reserve([address, total]);
        for (var i = 0; i < 5; i++)
        {
            _ = Assert.Throws<DomainRateLimitedException>(() => limiter.Reserve([address, total]));
        }

        // Only the first attempt reached the total; the blocked ones were refused before they counted.
        _ = limiter.Reserve([new AttemptKey("admin:address:192.0.2.2", 1), total]);
        _ = limiter.Reserve([new AttemptKey("admin:address:192.0.2.3", 1), total]);
        _ = Assert.Throws<DomainRateLimitedException>(() => limiter.Reserve([new AttemptKey("admin:address:192.0.2.4", 1), total]));
    }

    [Fact]
    public void MemoryStaysBoundedWhenEveryAttemptHasANewKey()
    {
        var limiter = new AttemptLimiter(new FakeTimeProvider(s_now));
        for (var i = 0; i < AttemptLimiter.MaxKeys + 5_000; i++)
        {
            _ = limiter.Reserve([new AttemptKey("code:address:" + i, 60)]);
        }

        Assert.True(limiter.KeyCount <= AttemptLimiter.MaxKeys);
    }

    [Theory]
    [InlineData("203.0.113.7", 64, "203.0.113.7")]
    [InlineData("::ffff:203.0.113.7", 64, "203.0.113.7")]
    [InlineData("2001:db8:1:2:aaaa:bbbb:cccc:dddd", 64, "2001:db8:1:2::/64")]
    [InlineData("2001:db8:1:2:aaaa:bbbb:cccc:dddd", 48, "2001:db8:1::/48")]
    [InlineData("2001:db8:1:ffff::1", 48, "2001:db8:1::/48")]
    public void AnIpv6AddressCountsAsItsNetwork(string address, int bits, string expected) =>
        Assert.Equal(expected, ClientIdentity.Describe(IPAddress.Parse(address), bits));

    [Fact]
    public void HeadersTheClientCanSetDoNotChangeItsAddress()
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse("198.51.100.9");
        context.Request.Headers["CF-Connecting-IP"] = "192.0.2.123";
        context.Request.Headers["X-Voxa-Device"] = Guid.NewGuid().ToString();
        var client = new ClientIdentity(new HttpContextAccessor { HttpContext = context });

        Assert.Equal("198.51.100.9", client.Address);
        Assert.Equal("198.51.100.9", client.Network);
    }
}
