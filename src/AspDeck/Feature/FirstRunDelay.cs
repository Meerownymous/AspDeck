namespace AspDeck.Feature;

/// <summary>
/// Feature that delays the first run of repeated work by the given time.
/// </summary>
// The app doesn't start if the span is below zero or above 49 days.
public sealed class FirstRunDelay(TimeSpan span) : FeatureEnvelope<IList<Func<DateTimeOffset, DateTimeOffset>>>(
    (firstRuns, _) =>
    {
        RefuseUselessSpan(span);
        firstRuns.Add(start => start + span);
    }
)
{
    private const int MAX_DAYS = 49;

    private static void RefuseUselessSpan(TimeSpan span)
    {
        if (span < TimeSpan.Zero || span > TimeSpan.FromDays(MAX_DAYS))
            throw new InvalidOperationException(
                $"The first run of a cycle cannot wait for {span}. "
                + $"The {nameof(FirstRunDelay)} needs a time from zero up to {MAX_DAYS} days."
            );
    }
}
