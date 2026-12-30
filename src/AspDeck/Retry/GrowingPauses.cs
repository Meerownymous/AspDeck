using System.Collections;

namespace AspDeck.Retry;

/// <summary>
/// Pauses between a number of tries, each twice as long as the one before.
/// </summary>
// Pauses stop growing at one day.
public sealed class GrowingPauses(TimeSpan firstPause, int tries) : IEnumerable<TimeSpan>
{
    private const int FIRST_PAUSE_MINUTES = 1;
    private const int TRIES = 14;
    private const int MAX_GROWN_PAUSE_DAYS = 1;

    /// <summary>
    /// Pauses between 14 tries, from one minute to a day.
    /// </summary>
    public GrowingPauses() : this(
        TimeSpan.FromMinutes(FIRST_PAUSE_MINUTES),
        TRIES
    )
    { }

    public IEnumerator<TimeSpan> GetEnumerator()
    {
        var pause = firstPause;
        for (var tryNumber = 1; tryNumber < tries; tryNumber++)
        {
            yield return pause;
            pause = Grown(pause);
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private static TimeSpan Grown(TimeSpan pause)
    {
        var longestPause = TimeSpan.FromDays(MAX_GROWN_PAUSE_DAYS);
        return
            pause < longestPause / 2
                ? pause * 2
                : TimeSpan.FromTicks(
                    Math.Max(pause.Ticks, longestPause.Ticks)
                );
    }
}
