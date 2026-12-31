using AspDeck.Cron;

namespace AspDeck.Feature;

/// <summary>
/// Feature that runs repeated work at the times of a cron pattern, such as "0 3 * * MON".
/// </summary>
// The pattern has five fields: minute, hour, day of the month, month and weekday. The app doesn't start if the pattern is
// invalid or names only days that don't exist. As in cron, one of the two days is enough if neither begins with a star.
public sealed class CronRunTimes(
    string pattern,
    TimeZoneInfo zone
) : FeatureEnvelope<IList<Func<DateTimeOffset, IEnumerable<DateTimeOffset>>>>(
    (runTimes, environment) =>
        RunTimesOrThrow(pattern, zone)
            .Configure(runTimes, environment)
)
{
    private const int FIELDS = 5;
    private const int DAYS_PER_WEEK = 7;
    private const int LEAP_YEAR = 2024;

    private static DayPickingRunTimes RunTimesOrThrow(string pattern, TimeZoneInfo zone)
    {
        var fields = pattern.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);
        if (fields.Length != FIELDS)
            throw new InvalidOperationException(
                $"The cron pattern '{pattern}' has {fields.Length} fields. "
                + "It needs five: minute, hour, day of the month, month and weekday."
            );
        var minutes = new CronFieldNumbers("minute", fields[0], (0, 59));
        return
            new DayPickingRunTimes(
                RunDaysOrThrow(pattern, fields[2], fields[3], fields[4]),
                zone,
                [
                    .. new CronFieldNumbers("hour", fields[1], (0, 23))
                        .SelectMany(hour =>
                            minutes.Select(minute => new TimeOnly(hour, minute))
                        )
                ]
            );
    }

    private static Func<DateOnly, bool> RunDaysOrThrow(string pattern, string day, string month, string weekday)
    {
        var days =
            new CronFieldNumbers(
                "day of the month",
                day,
                (1, 31)
            ).ToHashSet();
        var months =
            new CronFieldNumbers(
                "month",
                month,
                (1, 12),
                "JAN", "FEB", "MAR", "APR", "MAY", "JUN", "JUL", "AUG", "SEP", "OCT", "NOV", "DEC"
            ).ToHashSet();
        var weekdays =
            new CronFieldNumbers(
                "weekday",
                weekday,
                (0, DAYS_PER_WEEK),
                "SUN", "MON", "TUE", "WED", "THU", "FRI", "SAT", "SUN"
            ).Select(number => (DayOfWeek)(number % DAYS_PER_WEEK))
                .ToHashSet();
        var oneDayIsEnough = (day.StartsWith('*') || weekday.StartsWith('*')) is false;
        var longestMonthDays = months.Max(number => DateTime.DaysInMonth(LEAP_YEAR, number));
        if (oneDayIsEnough is false && longestMonthDays < days.Min())
            throw new InvalidOperationException(
                $"The cron pattern '{pattern}' names a day that no month in it has."
            );
        return
            date =>
                months.Contains(date.Month)
                && (
                    oneDayIsEnough
                        ? days.Contains(date.Day) || weekdays.Contains(date.DayOfWeek)
                        : days.Contains(date.Day) && weekdays.Contains(date.DayOfWeek)
                );
    }
}
