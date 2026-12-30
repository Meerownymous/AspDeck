namespace AspDeck.Feature;

/// <summary>
/// Feature that runs repeated work every day at the same time.
/// </summary>
public sealed class DailyRunTime(
    TimeOnly time,
    TimeZoneInfo zone
) : FeatureEnvelope<IList<Func<DateTimeOffset, IEnumerable<DateTimeOffset>>>>(
    new DayPickingRunTimes(_ => true, zone, time)
);
