using System.Collections;

namespace AspDeck.Retry;

/// <summary>
/// The given pauses between tries, with the last one repeated forever.
/// </summary>
// An empty list stays empty, so there is no further try.
public sealed class EndlessTries(IEnumerable<TimeSpan> pauses) : IEnumerable<TimeSpan>
{
    private const int FIRST_PAUSE_MINUTES = 1;
    private const int GROWING_TRIES = 10;

    /// <summary>
    /// Pauses that grow from one minute to about four hours and then stay that long.
    /// </summary>
    public EndlessTries() : this(
        new GrowingPauses(
            TimeSpan.FromMinutes(FIRST_PAUSE_MINUTES),
            GROWING_TRIES
        )
    )
    { }

    public IEnumerator<TimeSpan> GetEnumerator() =>
        pauses
            .Concat(
                pauses
                    .TakeLast(1)
                    .SelectMany(Repeated)
            ).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private static IEnumerable<TimeSpan> Repeated(TimeSpan pause)
    {
        while (true)
            yield return pause;
    }
}
