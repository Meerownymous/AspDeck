using AspDeck.Clock;

namespace AspDeck.Feature;

/// <summary>
/// Feature that delays the first run of repeated work until a time of day.
/// </summary>
public sealed class FirstRunTime(
    TimeOnly time,
    TimeZoneInfo zone
) : FeatureEnvelope<IList<Func<DateTimeOffset, DateTimeOffset>>>(
    (firstRuns, _) => firstRuns.Add(start => NextMoment(start, time, zone))
)
{
    private const int DAYS_TO_ASK = 3;

    private static DateTimeOffset NextMoment(DateTimeOffset start, TimeOnly time, TimeZoneInfo zone)
    {
        var today =
            DateOnly.FromDateTime(
                TimeZoneInfo
                    .ConvertTime(start, zone)
                    .DateTime
            );
        return
            Enumerable.Range(0, DAYS_TO_ASK)
                .SelectMany(days =>
                    new ZonedMoments(
                        today
                            .AddDays(days)
                            .ToDateTime(time),
                        zone
                    )
                ).Order()
                .First(moment => moment >= start);
    }
}
