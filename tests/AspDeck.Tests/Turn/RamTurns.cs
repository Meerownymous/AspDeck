using System.Collections.Concurrent;

namespace AspDeck.Tests.Turn;

/// <summary>
/// Turns in memory, which end by the given time.
/// </summary>
public sealed class RamTurns(Func<DateTimeOffset> now) : ITurns
{
    private readonly ConcurrentDictionary<string, (Guid Holder, DateTimeOffset End)> turns = new();

    /// <summary>
    /// Turns in memory, which end by the clock of the machine.
    /// </summary>
    public RamTurns() : this(() => DateTimeOffset.UtcNow)
    { }

    public Task<bool> Take(string name, Guid holder, TimeSpan span, CancellationToken cancel = default) =>
        Task.FromResult(
            turns.AddOrUpdate(
                name,
                _ => (holder, now() + span),
                (_, turn) =>
                    turn.End <= now() || turn.Holder == holder
                        ? (holder, now() + span)
                        : turn
            ).Holder == holder
        );
}
