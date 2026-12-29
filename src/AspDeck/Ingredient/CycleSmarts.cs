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
    // Each later run follows the pause, so its time of day moves on.
    public static Cycle FirstRunAt(this Cycle cycle, TimeOnly time, TimeZoneInfo zone) =>
        new Cycle(cycle, new FirstRunTime(time, zone));

    /// <summary>
    /// Cycle whose first run waits for a span of time.
    /// </summary>
    public static Cycle FirstRunAfter(this Cycle cycle, TimeSpan span) => new Cycle(cycle, new FirstRunDelay(span));

    /// <summary>
    /// Cycle that runs on one server at a time.
    /// </summary>
    public static Cycle WithTurns(this Cycle cycle, ITurns turns) =>
        new Cycle(cycle, new TurnTaking(turns));
}
