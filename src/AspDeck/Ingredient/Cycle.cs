using System.Runtime.CompilerServices;
using AspDeck.Feature;
using AspDeck.Null;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using FirstRuns = System.Collections.Generic.IList<System.Func<System.DateTimeOffset, System.DateTimeOffset>>;
using RunTimes = System.Collections.Generic.IList<System.Func<System.DateTimeOffset, System.Collections.Generic.IEnumerable<System.DateTimeOffset>>>;
using TurnFeature = AspDeck.IFeature<System.Collections.Generic.IList<AspDeck.ITurns>>;

namespace AspDeck.Ingredient;

/// <summary>
/// Work that an app repeats after a fixed pause or at fixed times.
/// </summary>
// With a pause, the first run starts as soon as the app has started, or at the time that a feature sets. The pause begins
// when the work ends. With fixed times, a time that passes while the work runs is left out. If there are two features of
// a kind, the last one wins. If a run throws, the error is logged, and the next run still happens. When the app stops, the
// work gets a signal and any wait ends. The app waits for the work as long as its ShutdownTimeout allows. It throws during
// configuration if the pause is below a millisecond or above 49 days, or if it needs either a pause or fixed times. With
// turns, it only works while it has the turn of its name, and it keeps the turn for a while after its work.
public sealed class Cycle : IngredientEnvelope
{
    private const int MAX_WAIT_HOURS = 1;

    private readonly string name;
    private readonly Func<Func<CancellationToken, Task>> startAsWork;
    private readonly (TimeSpan[] Pauses, TimeProvider Clock) timing;
    private readonly (IFeature<FirstRuns>[] FirstRuns, IFeature<RunTimes>[] RunTimes, TurnFeature[] Turns) features;

    private Cycle(
        string name,
        Func<Func<CancellationToken, Task>> startAsWork,
        (TimeSpan[] Pauses, TimeProvider Clock) timing,
        (IFeature<FirstRuns>[] FirstRuns, IFeature<RunTimes>[] RunTimes, TurnFeature[] Turns) features
    ) : base(
        new AsIngredient(builder =>
        {
            var work = startAsWork();
            var startAsFirstRun = FirstRun(features.FirstRuns, builder.Environment);
            var waitAtFirst =
                (CancellationToken cancel) =>
                    WaitUntil(
                        startAsFirstRun(timing.Clock.GetUtcNow()),
                        timing.Clock,
                        cancel
                    );
            (
                (timing.Pauses, RunTimesOrThrow(name, features.RunTimes, builder.Environment)) switch
                {
                    ([var pause], []) =>
                        PausingWork(name, work, (pause, timing.Clock), features.Turns, waitAtFirst),
                    ([], [.., var startAsTimes]) =>
                        new FixedTimesWork(
                            ($"cycle {name}", name),
                            startAsTimes,
                            timing.Clock,
                            features.Turns,
                            services => services.GetRequiredService<ILogger<Cycle>>(),
                            startAsFirstRun,
                            (moment, cancel) => WaitUntil(moment, timing.Clock, cancel),
                            logger => cancel => RunOrLogFailure(name, work, logger, cancel)
                        ),
                    ([], []) =>
                        throw new InvalidOperationException(
                            $"The cycle {name} has no pause and no fixed times. "
                            + $"Give it a pause, or add times such as .{nameof(CycleSmarts.DailyAt)}(…)."
                        ),
                    _ =>
                        throw new InvalidOperationException(
                            $"The cycle {name} has a pause and fixed times. Remove one of them."
                        )
                }
            ).Configure(builder);
        })
    )
    {
        this.name = name;
        this.startAsWork = startAsWork;
        this.timing = timing;
        this.features = features;
    }

    /// <summary>
    /// Cycle that uses the given clock.
    /// </summary>
    public Cycle(
        string name,
        TimeSpan pause,
        Func<CancellationToken, Task> work,
        TimeProvider clock,
        params IFeature<FirstRuns>[] features
    ) : this(
        name,
        () => work,
        ([pause], clock),
        (features, [], [])
    )
    { }

    /// <summary>
    /// Cycle that uses the system clock.
    /// </summary>
    public Cycle(
        string name,
        TimeSpan pause,
        Func<CancellationToken, Task> work,
        params IFeature<FirstRuns>[] features
    ) : this(
        name,
        pause,
        work,
        TimeProvider.System,
        features
    )
    { }

    /// <summary>
    /// Cycle whose work gets no cancellation signal.
    /// </summary>
    public Cycle(string name, TimeSpan pause, Func<Task> work, params IFeature<FirstRuns>[] features) : this(
        name,
        pause,
        _ => work(),
        features
    )
    { }

    /// <summary>
    /// Cycle whose work returns a ValueTask.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public Cycle(string name, TimeSpan pause, Func<ValueTask> work, params IFeature<FirstRuns>[] features) : this(
        name,
        pause,
        _ =>
            work()
                .AsTask(),
        features
    )
    { }

    /// <summary>
    /// Cycle whose work is done when the function returns.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public Cycle(string name, TimeSpan pause, Action work, params IFeature<FirstRuns>[] features) : this(
        name,
        pause,
        _ =>
        {
            work();
            return Task.CompletedTask;
        },
        features
    )
    { }

    /// <summary>
    /// Cycle that runs on one server at a time.
    /// </summary>
    public Cycle(string name, TimeSpan pause, Func<CancellationToken, Task> work, ITurns turns) : this(
        new Cycle(name, pause, work),
        new TurnTaking(turns)
    )
    { }

    /// <summary>
    /// Cycle that runs on one server at a time and whose work gets no cancellation signal.
    /// </summary>
    public Cycle(string name, TimeSpan pause, Func<Task> work, ITurns turns) : this(
        new Cycle(name, pause, work),
        new TurnTaking(turns)
    )
    { }

    /// <summary>
    /// Cycle that runs on one server at a time and whose work returns a ValueTask.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public Cycle(string name, TimeSpan pause, Func<ValueTask> work, ITurns turns) : this(
        new Cycle(name, pause, work),
        new TurnTaking(turns)
    )
    { }

    /// <summary>
    /// Cycle that runs on one server at a time and whose work is done when the function returns.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public Cycle(string name, TimeSpan pause, Action work, ITurns turns) : this(
        new Cycle(name, pause, work),
        new TurnTaking(turns)
    )
    { }

    /// <summary>
    /// Cycle that uses the given clock and needs fixed times.
    /// </summary>
    public Cycle(string name, Func<CancellationToken, Task> work, TimeProvider clock) : this(
        name,
        () => work,
        ([], clock),
        ([], [], [])
    )
    { }

    /// <summary>
    /// Cycle that needs fixed times.
    /// </summary>
    public Cycle(string name, Func<CancellationToken, Task> work) : this(name, work, TimeProvider.System)
    { }

    /// <summary>
    /// Cycle that needs fixed times and whose work gets no cancellation signal.
    /// </summary>
    public Cycle(string name, Func<Task> work) : this(name, _ => work())
    { }

    /// <summary>
    /// Cycle that needs fixed times and whose work returns a ValueTask.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public Cycle(string name, Func<ValueTask> work) : this(
        name,
        _ =>
            work()
                .AsTask()
    )
    { }

    /// <summary>
    /// Cycle that needs fixed times and whose work is done when the function returns.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public Cycle(string name, Action work) : this(
        name,
        _ =>
        {
            work();
            return Task.CompletedTask;
        }
    )
    { }

    /// <summary>
    /// Cycle that uses the given clock and whose work is made when the app starts.
    /// </summary>
    public Cycle(
        string name,
        TimeSpan pause,
        INonNull<Func<CancellationToken, Task>> work,
        TimeProvider clock,
        params IFeature<FirstRuns>[] features
    ) : this(
        name,
        work.Value,
        ([pause], clock),
        (features, [], [])
    )
    { }

    /// <summary>
    /// Cycle whose work is made when the app starts.
    /// </summary>
    public Cycle(
        string name,
        TimeSpan pause,
        INonNull<Func<CancellationToken, Task>> work,
        params IFeature<FirstRuns>[] features
    ) : this(
        name,
        pause,
        work,
        TimeProvider.System,
        features
    )
    { }

    /// <summary>
    /// Cycle that uses the given clock, needs fixed times, and whose work is made when the app starts.
    /// </summary>
    public Cycle(string name, INonNull<Func<CancellationToken, Task>> work, TimeProvider clock) : this(
        name,
        work.Value,
        ([], clock),
        ([], [], [])
    )
    { }

    /// <summary>
    /// Cycle that needs fixed times and whose work is made when the app starts.
    /// </summary>
    public Cycle(string name, INonNull<Func<CancellationToken, Task>> work) : this(name, work, TimeProvider.System)
    { }

    /// <summary>
    /// The given cycle with more features.
    /// </summary>
    public Cycle(Cycle cycle, params IFeature<FirstRuns>[] features) : this(
        cycle.name,
        cycle.startAsWork,
        cycle.timing,
        ([.. cycle.features.FirstRuns, .. features], cycle.features.RunTimes, cycle.features.Turns)
    )
    { }

    /// <summary>
    /// The given cycle, running on one server at a time.
    /// </summary>
    // If there are two of these features, the last one wins.
    public Cycle(Cycle cycle, TurnFeature turns) : this(
        cycle.name,
        cycle.startAsWork,
        cycle.timing,
        (cycle.features.FirstRuns, cycle.features.RunTimes, [.. cycle.features.Turns, turns])
    )
    { }

    /// <summary>
    /// The given cycle, running at fixed times.
    /// </summary>
    // If there are two of these features, the last one wins.
    public Cycle(Cycle cycle, IFeature<RunTimes> runTimes) : this(
        cycle.name,
        cycle.startAsWork,
        cycle.timing,
        (cycle.features.FirstRuns, [.. cycle.features.RunTimes, runTimes], cycle.features.Turns)
    )
    { }

    private static IIngredient PausingWork(
        string name,
        Func<CancellationToken, Task> work,
        (TimeSpan Pause, TimeProvider Clock) timing,
        TurnFeature[] turns,
        Func<CancellationToken, Task> waitAtFirst
    ) =>
        new JoinedIngredient(
            new VerifiedPause($"cycle {name}", timing.Pause),
            new TurnTakingWork(
                ($"cycle {name}", name),
                (timing.Pause, timing.Pause, timing.Clock),
                turns,
                services => services.GetRequiredService<ILogger<Cycle>>(),
                waitAtFirst,
                logger =>
                    async (cancel, _) =>
                    {
                        await RunOrLogFailure(name, work, logger, cancel);
                        return timing.Pause;
                    }
            )
        );

    private static IReadOnlyList<Func<DateTimeOffset, IEnumerable<DateTimeOffset>>> RunTimesOrThrow(
        string name,
        IFeature<RunTimes>[] features,
        IHostEnvironment environment
    )
    {
        var runTimes = new List<Func<DateTimeOffset, IEnumerable<DateTimeOffset>>>();
        try
        {
            new JoinedFeature<RunTimes>(features)
                .Configure(runTimes, environment);
        }
        catch (InvalidOperationException exception)
        {
            throw new InvalidOperationException(
                $"The cycle {name} has no valid times. {exception.Message}",
                exception
            );
        }
        return runTimes;
    }

    private static Func<DateTimeOffset, DateTimeOffset> FirstRun(
        IFeature<FirstRuns>[] features,
        IHostEnvironment environment
    )
    {
        var firstRuns = new List<Func<DateTimeOffset, DateTimeOffset>> { start => start };
        new JoinedFeature<FirstRuns>(features)
            .Configure(firstRuns, environment);
        return firstRuns[^1];
    }

    private static async Task WaitUntil(DateTimeOffset moment, TimeProvider clock, CancellationToken cancel)
    {
        var longestWait = TimeSpan.FromHours(MAX_WAIT_HOURS);
        do
            await Task.Delay(
                TimeUntil(moment, clock) < longestWait ? TimeUntil(moment, clock) : longestWait,
                clock,
                cancel
            );
        while (TimeUntil(moment, clock) > TimeSpan.Zero);
    }

    private static TimeSpan TimeUntil(DateTimeOffset moment, TimeProvider clock) =>
        TimeSpan.FromMilliseconds(
            Math.Max(
                0,
                Math.Ceiling((moment - clock.GetUtcNow()).TotalMilliseconds)
            )
        );

    private static async Task RunOrLogFailure(
        string name,
        Func<CancellationToken, Task> work,
        ILogger logger,
        CancellationToken cancel
    )
    {
        try
        {
            await work(cancel);
        }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested)
        { }
        catch (Exception exception)
        {
            logger.LogError(exception, "A run of the cycle {Cycle} failed.", name);
        }
    }
}

/// <summary>
/// Smarts that set an option of repeated work.
/// </summary>
public static partial class CycleSmarts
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
