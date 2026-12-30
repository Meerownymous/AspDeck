using System.Runtime.CompilerServices;
using AspDeck.Feature;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using FirstRuns = System.Collections.Generic.IList<System.Func<System.DateTimeOffset, System.DateTimeOffset>>;
using TurnFeature = AspDeck.IFeature<System.Collections.Generic.IList<AspDeck.ITurns>>;

namespace AspDeck.Ingredient;

/// <summary>
/// Work an app repeats after a fixed pause.
/// </summary>
// The first run comes as soon as the app has started, or when a feature says. Of two such features the last one counts.
// The pause begins as the work ends.
// A run that throws is an error in the log, and the next one comes.
// As the app stops, the work gets a signal and a wait ends.
// The app waits for the work by its ShutdownTimeout.
// It throws as it is configured with a pause below a millisecond or above 49 days.
// With turns, it works while it has the turn of its name, and keeps the turn for the pause behind its work.
public sealed class Cycle : IngredientEnvelope
{
    private readonly string name;
    private readonly Func<CancellationToken, Task> work;
    private readonly (TimeSpan Pause, TimeProvider Clock) timing;
    private readonly (IFeature<FirstRuns>[] FirstRuns, TurnFeature[] Turns) features;

    private Cycle(
        string name,
        Func<CancellationToken, Task> work,
        (TimeSpan Pause, TimeProvider Clock) timing,
        (IFeature<FirstRuns>[] FirstRuns, TurnFeature[] Turns) features
    ) : base(
        new JoinedIngredient(
            new VerifiedPause($"cycle {name}", timing.Pause),
            new AsIngredient(builder =>
            {
                var startAsFirstRun = FirstRun(features.FirstRuns, builder.Environment);
                new TurnTakingWork(
                    ($"cycle {name}", name),
                    (timing.Pause, timing.Pause, timing.Clock),
                    features.Turns,
                    services => services.GetRequiredService<ILogger<Cycle>>(),
                    cancel => WaitForFirstRun(startAsFirstRun, timing.Clock, cancel),
                    logger =>
                        async (cancel, _) =>
                        {
                            await RunOrLogFailure(name, work, logger, cancel);
                            return timing.Pause;
                        }
                ).Configure(builder);
            })
        )
    )
    {
        this.name = name;
        this.work = work;
        this.timing = timing;
        this.features = features;
    }

    /// <summary>
    /// Cycle by the given clock.
    /// </summary>
    public Cycle(
        string name,
        TimeSpan pause,
        Func<CancellationToken, Task> work,
        TimeProvider clock,
        params IFeature<FirstRuns>[] features
    ) : this(
        name,
        work,
        (pause, clock),
        (features, [])
    )
    { }

    /// <summary>
    /// Cycle by the clock of the machine.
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
    /// Cycle whose work gets no signal of a stop.
    /// </summary>
    public Cycle(string name, TimeSpan pause, Func<Task> work, params IFeature<FirstRuns>[] features) : this(
        name,
        pause,
        _ => work(),
        features
    )
    { }

    /// <summary>
    /// Cycle whose work gives a ValueTask.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public Cycle(string name, TimeSpan pause, Func<ValueTask> work, params IFeature<FirstRuns>[] features) : this(
        name,
        pause,
        _ => work().AsTask(),
        features
    )
    { }

    /// <summary>
    /// Cycle whose work is done as the function returns.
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
    /// Cycle on one server at a time, whose work gets no signal of a stop.
    /// </summary>
    public Cycle(string name, TimeSpan pause, Func<Task> work, ITurns turns) : this(
        new Cycle(name, pause, work),
        new TurnTaking(turns)
    )
    { }

    /// <summary>
    /// Cycle on one server at a time, whose work gives a ValueTask.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public Cycle(string name, TimeSpan pause, Func<ValueTask> work, ITurns turns) : this(
        new Cycle(name, pause, work),
        new TurnTaking(turns)
    )
    { }

    /// <summary>
    /// Cycle on one server at a time, whose work is done as the function returns.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public Cycle(string name, TimeSpan pause, Action work, ITurns turns) : this(
        new Cycle(name, pause, work),
        new TurnTaking(turns)
    )
    { }

    /// <summary>
    /// The given cycle with further features.
    /// </summary>
    public Cycle(Cycle cycle, params IFeature<FirstRuns>[] features) : this(
        cycle.name,
        cycle.work,
        cycle.timing,
        ([.. cycle.features.FirstRuns, .. features], cycle.features.Turns)
    )
    { }

    /// <summary>
    /// The given cycle, on one server at a time.
    /// </summary>
    // Of two such features the last one counts.
    public Cycle(Cycle cycle, TurnFeature turns) : this(
        cycle.name,
        cycle.work,
        cycle.timing,
        (cycle.features.FirstRuns, [.. cycle.features.Turns, turns])
    )
    { }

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

    private static async Task WaitForFirstRun(
        Func<DateTimeOffset, DateTimeOffset> startAsFirstRun,
        TimeProvider clock,
        CancellationToken cancel
    )
    {
        var moment = startAsFirstRun(clock.GetUtcNow());
        do
            await Task.Delay(
                TimeUntil(moment, clock),
                clock,
                cancel
            );
        while (IsJustAhead(moment, clock));
    }

    private static bool IsJustAhead(DateTimeOffset moment, TimeProvider clock) =>
        TimeUntil(moment, clock) > TimeSpan.Zero
        && TimeUntil(moment, clock) <= TimeSpan.FromSeconds(1);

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
