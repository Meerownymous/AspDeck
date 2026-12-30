namespace AspDeck.Feature;

/// <summary>
/// Feature that delays the first run of repeated work until a time of day.
/// </summary>
// If the clock skips that time on the day of the run, the run moves by the same amount: 02:30 becomes 03:30. If the time
// comes twice on that day, the next one counts.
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
                    Moments(
                        today
                            .AddDays(days)
                            .ToDateTime(time),
                        zone
                    )
                ).Order()
                .First(moment => moment >= start);
    }

    private static IEnumerable<DateTimeOffset> Moments(DateTime localTime, TimeZoneInfo zone) =>
        Offsets(
            localTime,
            zone
        ).Select(offset => new DateTimeOffset(localTime, offset));

    private static TimeSpan[] Offsets(DateTime localTime, TimeZoneInfo zone) =>
        zone.IsAmbiguousTime(localTime)
            ? zone.GetAmbiguousTimeOffsets(localTime)
            : [
                zone.GetUtcOffset(localTime)
            ];
}
