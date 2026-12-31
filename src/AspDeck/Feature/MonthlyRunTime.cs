namespace AspDeck.Feature;

/// <summary>
/// Feature that runs repeated work every month on the same day and at the same time.
/// </summary>
// A month that is too short for the day has its run on its last day. The app doesn't start if the day is not between 1
// and 31.
public sealed class MonthlyRunTime(
    int day,
    TimeOnly time,
    TimeZoneInfo zone
) : FeatureEnvelope<IList<Func<DateTimeOffset, IEnumerable<DateTimeOffset>>>>(
    (runTimes, environment) =>
    {
        RefuseUselessDay(day);
        new DayPickingRunTimes(date => IsRunDay(date, day), zone, time)
            .Configure(runTimes, environment);
    }
)
{
    private const int MAX_DAY = 31;

    private static void RefuseUselessDay(int day)
    {
        if (day is < 1 or > MAX_DAY)
            throw new InvalidOperationException(
                $"A monthly run cannot come on day {day}. "
                + $"The {nameof(MonthlyRunTime)} needs a day from 1 to {MAX_DAY}."
            );
    }

    private static bool IsRunDay(DateOnly date, int day) =>
        date.Day == Math.Min(
            day,
            DateTime.DaysInMonth(date.Year, date.Month)
        );
}
