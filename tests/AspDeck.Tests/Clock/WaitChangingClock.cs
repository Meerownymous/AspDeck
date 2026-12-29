namespace AspDeck.Tests.Clock;

/// <summary>
/// Clock that changes how long its timers wait.
/// </summary>
public sealed class WaitChangingClock(Func<TimeSpan, TimeSpan> dueTimeAsWait) : TimeProvider
{
    /// <summary>
    /// Clock whose timers all wait the given time.
    /// </summary>
    public WaitChangingClock(TimeSpan wait) : this(_ => wait)
    { }

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period) =>
        base.CreateTimer(
            callback,
            state,
            dueTimeAsWait(dueTime),
            period
        );
}
