namespace AspDeck.Tests.Limit;

/// <summary>
/// Clock that shows the given time since it started.
/// </summary>
public sealed class GivenClock(Func<TimeSpan> timeSinceStart) : TimeProvider
{
    /// <summary>
    /// Clock that doesn't move.
    /// </summary>
    public GivenClock() : this(() => TimeSpan.Zero)
    { }

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override long GetTimestamp() => timeSinceStart().Ticks;
}
