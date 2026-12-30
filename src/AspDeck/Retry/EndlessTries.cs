using System.Collections;

namespace AspDeck.Retry;

/// <summary>
/// The given pauses between tries, the last one again and again without end.
/// </summary>
// An empty list stays empty, so no further try follows.
public sealed class EndlessTries(IEnumerable<TimeSpan> pauses) : IEnumerable<TimeSpan>
{
    /// <summary>
    /// Pauses that grow from one minute to about four hours, and stay there.
    /// </summary>
    public EndlessTries() : this(new GrowingPauses())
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
