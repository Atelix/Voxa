using Voxa.Abstractions;
using Voxa.Abstractions.Services;

namespace Voxa.Services;

/// <summary>
/// Attempts per key in a sliding window of <see cref="Window"/>, kept in memory only: a restart forgets them, and
/// nothing about the client is written to disk. An attempt is counted before it is checked and removed again when it
/// succeeds, in one lock, so a burst of parallel requests gets no more tries than one request after another.
/// </summary>
public sealed class AttemptLimiter(TimeProvider time) : IAttemptLimiter
{
    /// <summary>How long failures count, and so how long a blocked client waits.</summary>
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(10);

    /// <summary>
    /// The most keys kept at once. Every key is a real network address or network, so this is only reached by an
    /// attacker with very many of them; then the oldest keys are dropped first, so memory stays bounded.
    /// </summary>
    public const int MaxKeys = 100_000;

    private readonly Lock _lock = new();
    private readonly Dictionary<string, List<(DateTimeOffset At, long Id)>> _attempts = new(StringComparer.Ordinal);
    private long _nextId;

    public AttemptReservation Reserve(IReadOnlyList<AttemptKey> keys)
    {
        ArgumentNullException.ThrowIfNull(keys);
        var now = time.GetUtcNow();
        lock (_lock)
        {
            foreach (var key in keys)
            {
                var attempts = Recent(key.Key, now);
                if (attempts is not null && attempts.Count >= key.MaxFailures)
                {
                    throw new DomainRateLimitedException(attempts[0].At + Window - now);
                }
            }

            var id = ++_nextId;
            foreach (var key in keys)
            {
                var attempts = Recent(key.Key, now);
                if (attempts is null)
                {
                    MakeRoom(now);
                    attempts = [];
                    _attempts[key.Key] = attempts;
                }

                attempts.Add((now, id));
            }

            return new AttemptReservation(keys, id);
        }
    }

    public void Release(AttemptReservation reservation)
    {
        ArgumentNullException.ThrowIfNull(reservation);
        lock (_lock)
        {
            foreach (var key in reservation.Keys)
            {
                if (_attempts.TryGetValue(key.Key, out var attempts))
                {
                    _ = attempts.RemoveAll(a => a.Id == reservation.Id);
                    if (attempts.Count == 0)
                    {
                        _ = _attempts.Remove(key.Key);
                    }
                }
            }
        }
    }

    /// <summary>The number of keys held now, for tests.</summary>
    public int KeyCount
    {
        get
        {
            lock (_lock)
            {
                return _attempts.Count;
            }
        }
    }

    private List<(DateTimeOffset At, long Id)>? Recent(string key, DateTimeOffset now)
    {
        if (!_attempts.TryGetValue(key, out var attempts))
        {
            return null;
        }

        _ = attempts.RemoveAll(a => a.At + Window <= now);
        return attempts;
    }

    /// <summary>Before a new key: drop expired keys when full, and if it is still full the tenth with the oldest attempts.</summary>
    private void MakeRoom(DateTimeOffset now)
    {
        if (_attempts.Count < MaxKeys)
        {
            return;
        }

        foreach (var key in _attempts.Where(p => p.Value.All(a => a.At + Window <= now)).Select(static p => p.Key).ToList())
        {
            _ = _attempts.Remove(key);
        }

        if (_attempts.Count < MaxKeys)
        {
            return;
        }

        var oldest = _attempts.OrderBy(static p => p.Value.Count == 0 ? DateTimeOffset.MinValue : p.Value[^1].At)
                              .Take(MaxKeys / 10).Select(static p => p.Key).ToList();
        foreach (var key in oldest)
        {
            _ = _attempts.Remove(key);
        }
    }
}
