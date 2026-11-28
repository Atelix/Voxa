namespace Voxa.Abstractions.Services;

/// <summary>
/// Counts failed attempts (wrong codes, wrong passwords) per client, in memory only. An attempt counts as failed from
/// the moment it starts, so parallel requests cannot all pass before the first failure is written down.
/// </summary>
public interface IAttemptLimiter
{
    /// <summary>Counts an attempt for every key, unless one of them is at its limit.</summary>
    /// <exception cref="DomainRateLimitedException">One of the keys has too many recent attempts.</exception>
    AttemptReservation Reserve(IReadOnlyList<AttemptKey> keys);

    /// <summary>The attempt succeeded, so it no longer counts against the client.</summary>
    void Release(AttemptReservation reservation);
}

/// <summary>A client key with its own limit, such as a network address (shared by a hall) or the whole API.</summary>
public sealed record AttemptKey(string Key, int MaxFailures);

/// <summary>An attempt that counts as failed until it is released.</summary>
public sealed record AttemptReservation(IReadOnlyList<AttemptKey> Keys, long Id);
