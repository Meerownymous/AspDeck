using System.Collections.Concurrent;

namespace AspDeck.Testing;

/// <summary>
/// Turns in memory that end according to the given clock.
/// </summary>
public sealed class RamTurns(TimeProvider clock) : ITurns
{
    private readonly ConcurrentDictionary<string, (Guid Holder, DateTimeOffset End)> turns = new();

    /// <summary>
    /// Turns in memory that end according to the system clock.
    /// </summary>
    public RamTurns() : this(TimeProvider.System)
    { }

    public Task<bool> Take(string name, Guid holder, TimeSpan span, CancellationToken cancel = default)
    {
        cancel.ThrowIfCancellationRequested();
        var now = clock.GetUtcNow();
        return Task.FromResult(
            turns.AddOrUpdate(
                name,
                _ => (holder, now + span),
                (_, turn) =>
                    turn.End <= now || turn.Holder == holder
                        ? (holder, now + span)
                        : turn
            ).Holder == holder
        );
    }
}
