using AspDeck.Clock;

namespace AspDeck.Feature;

/// <summary>
/// Feature that runs repeated work at fixed times on the days that a function picks.
/// </summary>
// If the clock skips a time, the run moves by the same amount: 02:30 becomes 03:30. If a time comes twice, the run comes
// at the first one. Work that runs in every hour of the day runs in both.
public sealed class DayPickingRunTimes(
    Func<DateOnly, bool> isRunDay,
    TimeZoneInfo zone,
    params TimeOnly[] times
) : FeatureEnvelope<IList<Func<DateTimeOffset, IEnumerable<DateTimeOffset>>>>(
    (runTimes, _) =>
    {
        var everyHour = HasEveryHour(times);
        runTimes.Add(start =>
            Days(start, zone)
                .Where(isRunDay)
                .SelectMany(day =>
                    times
                        .SelectMany(time =>
                            new ZonedMoments(
                                day.ToDateTime(time),
                                zone
                            ).Take(everyHour ? 2 : 1)
                        ).Distinct()
                        .Order()
                ).SkipWhile(moment => moment < start)
        );
    }
)
{
    private const int HOURS_PER_DAY = 24;

    private static bool HasEveryHour(TimeOnly[] times) =>
        times
            .Select(time => time.Hour)
            .Distinct()
            .Count() == HOURS_PER_DAY;

    private static IEnumerable<DateOnly> Days(DateTimeOffset start, TimeZoneInfo zone)
    {
        var firstDay =
            DateOnly.FromDateTime(
                TimeZoneInfo
                    .ConvertTime(start, zone)
                    .DateTime
            );
        return
            Enumerable.Range(0, DateOnly.MaxValue.DayNumber - firstDay.DayNumber)
                .Select(firstDay.AddDays);
    }
}
