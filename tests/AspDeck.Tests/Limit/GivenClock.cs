namespace AspDeck.Tests.Limit;

/// <summary>
/// Clock that shows the given time since its start.
/// </summary>
public sealed class GivenClock(Func<TimeSpan> timeSinceStart) : TimeProvider
{
    /// <summary>
    /// Clock that stands still.
    /// </summary>
    public GivenClock() : this(() => TimeSpan.Zero)
    { }

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override long GetTimestamp() => timeSinceStart().Ticks;
}
