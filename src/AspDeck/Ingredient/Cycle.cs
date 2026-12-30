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
    private const int MIN_PAUSE_MILLISECONDS = 1;
    private const int MAX_PAUSE_DAYS = 49;
    private const int MIN_TURN_MINUTES = 1;
    private const int TAKES_PER_TURN = 3;
    private const int MAX_ANSWER_SECONDS = 10;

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
        new AsIngredient(builder =>
        {
            RefuseUselessPause(name, timing.Pause);
            var startAsFirstRun = FirstRun(features.FirstRuns, builder.Environment);
            var allTurns = new List<ITurns>();
            new JoinedFeature<IList<ITurns>>(features.Turns)
                .Configure(allTurns, builder.Environment);
            builder.Services.AddSingleton<IHostedService>(services =>
                new RepeatedWork(
                    cancel => WaitForFirstRun(startAsFirstRun, timing.Clock, cancel),
                    RunAsNextPause(
                        name,
                        work,
                        timing,
                        allTurns,
                        services.GetRequiredService<ILogger<Cycle>>()
                    ),
                    (pause, cancel) => Task.Delay(pause, timing.Clock, cancel),
                    services.GetRequiredService<IHostApplicationLifetime>()
                )
            );
        })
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
    /// Cycle whose work is done as the function returns.
    /// </summary>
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

    private static Func<CancellationToken, Task<TimeSpan>> RunAsNextPause(
        string name,
        Func<CancellationToken, Task> work,
        (TimeSpan Pause, TimeProvider Clock) timing,
        IReadOnlyList<ITurns> allTurns,
        ILogger logger
    )
    {
        var holder = Guid.NewGuid();
        return
            allTurns is [.., var turns]
                ? cancel =>
                    RunInTurn(
                        name,
                        work,
                        timing,
                        (span, stop) =>
                            TakeTurn(
                                name,
                                cancelTake => turns.Take(name, holder, span, cancelTake),
                                timing.Clock,
                                logger,
                                stop
                            ),
                        logger,
                        cancel
                    )
                : async cancel =>
                {
                    await RunOrLogFailure(name, work, logger, cancel);
                    return timing.Pause;
                };
    }

    private static async Task<TimeSpan> RunInTurn(
        string name,
        Func<CancellationToken, Task> work,
        (TimeSpan Pause, TimeProvider Clock) timing,
        Func<TimeSpan, CancellationToken, Task<TurnAnswer>> take,
        ILogger logger,
        CancellationToken cancel
    )
    {
        var shortestTurn = TimeSpan.FromMinutes(MIN_TURN_MINUTES);
        var span = timing.Pause > shortestTurn ? timing.Pause : shortestTurn;
        var taken = await take(span, cancel) == TurnAnswer.Taken;
        if (cancel.IsCancellationRequested)
            await take(TimeSpan.Zero, CancellationToken.None);
        else if (taken)
        {
            await RunAndKeepTurn(
                name,
                work,
                stop => Task.Delay(span / TAKES_PER_TURN, timing.Clock, stop),
                stop => take(span, stop),
                logger,
                cancel
            );
            await take(timing.Pause, CancellationToken.None);
        }
        return taken || timing.Pause < shortestTurn ? timing.Pause : shortestTurn;
    }

    private static async Task RunAndKeepTurn(
        string name,
        Func<CancellationToken, Task> work,
        Func<CancellationToken, Task> wait,
        Func<CancellationToken, Task<TurnAnswer>> retakeAsAnswer,
        ILogger logger,
        CancellationToken cancel
    )
    {
        using var workStop = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        using var workEnd = new CancellationTokenSource();
        var keptTurn =
            KeepTurn(
                name,
                wait,
                retakeAsAnswer,
                workStop,
                logger,
                workEnd.Token
            );
        await RunOrLogFailure(name, work, logger, workStop.Token);
        await workEnd.CancelAsync();
        await keptTurn;
    }

    private static async Task KeepTurn(
        string name,
        Func<CancellationToken, Task> wait,
        Func<CancellationToken, Task<TurnAnswer>> retakeAsAnswer,
        CancellationTokenSource workStop,
        ILogger logger,
        CancellationToken cancel
    )
    {
        try
        {
            var earlierAnswer = TurnAnswer.Taken;
            var answer = TurnAnswer.Taken;
            while (answer == TurnAnswer.Taken || (answer, earlierAnswer) == (TurnAnswer.Unknown, TurnAnswer.Taken))
            {
                await wait(cancel);
                earlierAnswer = answer;
                answer = await retakeAsAnswer(cancel);
            }
            cancel.ThrowIfCancellationRequested();
            LogOrPrint(
                () => logger.LogWarning("The cycle {Cycle} lost its turn, so its work was told to stop.", name),
                $"The cycle {name} lost its turn, so its work was told to stop."
            );
            await RunOrLogFailure(name, _ => workStop.CancelAsync(), logger, cancel);
        }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested)
        { }
    }

    private static async Task<TurnAnswer> TakeTurn(
        string name,
        Func<CancellationToken, Task<bool>> take,
        TimeProvider clock,
        ILogger logger,
        CancellationToken cancel
    )
    {
        using var takeStop = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        var answer = TurnAnswer.Unknown;
        try
        {
            answer =
                await take(takeStop.Token)
                    .WaitAsync(
                        TimeSpan.FromSeconds(MAX_ANSWER_SECONDS),
                        clock,
                        cancel
                    )
                        ? TurnAnswer.Taken
                        : TurnAnswer.Refused;
        }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested)
        { }
        catch (Exception exception)
        {
            LogOrPrint(
                () => logger.LogError(exception, "The cycle {Cycle} could not ask for its turn.", name),
                $"The cycle {name} could not ask for its turn. {exception}"
            );
            await RunOrLogFailure(name, _ => takeStop.CancelAsync(), logger, cancel);
        }
        return answer;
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

    private static void RefuseUselessPause(string name, TimeSpan pause)
    {
        if (pause < TimeSpan.FromMilliseconds(MIN_PAUSE_MILLISECONDS) || pause > TimeSpan.FromDays(MAX_PAUSE_DAYS))
            throw new InvalidOperationException(
                $"The cycle {name} has a pause of {pause}. "
                + $"It needs one between {MIN_PAUSE_MILLISECONDS} millisecond and {MAX_PAUSE_DAYS} days."
            );
    }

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
            LogOrPrint(
                () => logger.LogError(exception, "A run of the cycle {Cycle} failed.", name),
                $"A run of the cycle {name} failed. {exception}"
            );
        }
    }

    private static void LogOrPrint(Action log, string line)
    {
        try
        {
            log();
        }
        catch (Exception logFailure)
        {
            Console.Error.WriteLine(line);
            Console.Error.WriteLine($"Its log failed too. {logFailure}");
        }
    }

    private enum TurnAnswer
    {
        Taken,
        Refused,
        Unknown
    }

    private sealed class RepeatedWork(
        Func<CancellationToken, Task> waitAtFirst,
        Func<CancellationToken, Task<TimeSpan>> runAsNextPause,
        Func<TimeSpan, CancellationToken, Task> wait,
        IHostApplicationLifetime lifetime
    ) : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var appStart = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            using var started = lifetime.ApplicationStarted.Register(() => appStart.TrySetResult());
            using var stopSource = new CancellationTokenSource();
            using var stopping = lifetime.ApplicationStopping.Register(() => stopSource.CancelAsync());
            using var disposing = stoppingToken.Register(() => stopSource.CancelAsync());
            var cancel = stopSource.Token;
            try
            {
                await appStart.Task.WaitAsync(cancel);
                await waitAtFirst(cancel);
                while (cancel.IsCancellationRequested is false)
                {
                    var pause = await runAsNextPause(cancel);
                    await wait(pause, cancel);
                }
            }
            catch (OperationCanceledException) when (cancel.IsCancellationRequested)
            { }
        }
    }
}
