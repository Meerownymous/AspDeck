using AspDeck.Feature;

namespace AspDeck.Ingredient;

/// <summary>
/// Smarts that set an option of repeated work.
/// </summary>
public static class CycleSmarts
{
    /// <summary>
    /// Cycle whose first run waits for a time of day.
    /// </summary>
    // Each later run starts after the pause, so its time of day shifts.
    public static Cycle FirstRunAt(this Cycle cycle, TimeOnly time, TimeZoneInfo zone) =>
        new Cycle(cycle, new FirstRunTime(time, zone));

    /// <summary>
    /// Cycle whose first run starts after a delay.
    /// </summary>
    public static Cycle FirstRunAfter(this Cycle cycle, TimeSpan span) => new Cycle(cycle, new FirstRunDelay(span));

    /// <summary>
    /// Cycle that runs every day at the same time.
    /// </summary>
    public static Cycle DailyAt(this Cycle cycle, TimeOnly time, TimeZoneInfo zone) =>
        new Cycle(cycle, new DailyRunTime(time, zone));

    /// <summary>
    /// Cycle that runs every week on the same day and at the same time.
    /// </summary>
    public static Cycle WeeklyAt(this Cycle cycle, DayOfWeek weekday, TimeOnly time, TimeZoneInfo zone) =>
        new Cycle(cycle, new WeeklyRunTime(weekday, time, zone));

    /// <summary>
    /// Cycle that runs every month on the same day and at the same time.
    /// </summary>
    // A month that is too short for the day has its run on its last day.
    public static Cycle MonthlyAt(this Cycle cycle, int day, TimeOnly time, TimeZoneInfo zone) =>
        new Cycle(cycle, new MonthlyRunTime(day, time, zone));

    /// <summary>
    /// Cycle that runs at the times of a cron pattern, such as "0 3 * * MON".
    /// </summary>
    public static Cycle At(this Cycle cycle, string cronPattern, TimeZoneInfo zone) =>
        new Cycle(cycle, new CronRunTimes(cronPattern, zone));

    /// <summary>
    /// Cycle that runs on one server at a time.
    /// </summary>
    public static Cycle WithTurns(this Cycle cycle, ITurns turns) =>
        new Cycle(cycle, new TurnTaking(turns));
}
