namespace AspDeck.Feature;

/// <summary>
/// Feature that runs repeated work every week on the same day and at the same time.
/// </summary>
public sealed class WeeklyRunTime(
    DayOfWeek weekday,
    TimeOnly time,
    TimeZoneInfo zone
) : FeatureEnvelope<IList<Func<DateTimeOffset, IEnumerable<DateTimeOffset>>>>(
    new DayPickingRunTimes(date => date.DayOfWeek == weekday, zone, time)
);
