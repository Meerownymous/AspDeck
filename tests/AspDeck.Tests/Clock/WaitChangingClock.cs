namespace AspDeck.Tests.Clock;

/// <summary>
/// Clock that changes how long the timers of the given one wait.
/// </summary>
public sealed class WaitChangingClock(TimeProvider inner, Func<TimeSpan, TimeSpan> dueTimeAsWait) : TimeProvider
{
    /// <summary>
    /// Clock of the machine that changes how long its timers wait.
    /// </summary>
    public WaitChangingClock(Func<TimeSpan, TimeSpan> dueTimeAsWait) : this(TimeProvider.System, dueTimeAsWait)
    { }

    /// <summary>
    /// Clock whose timers all wait the given time.
    /// </summary>
    public WaitChangingClock(TimeSpan wait) : this(_ => wait)
    { }

    public override long TimestampFrequency => inner.TimestampFrequency;

    public override long GetTimestamp() => inner.GetTimestamp();

    public override DateTimeOffset GetUtcNow() => inner.GetUtcNow();

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period) =>
        inner.CreateTimer(
            callback,
            state,
            dueTimeAsWait(dueTime),
            period
        );
}
