using AspDeck.Feature;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using FirstRuns = System.Collections.Generic.IList<System.Func<System.DateTimeOffset, System.DateTimeOffset>>;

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
public sealed class Cycle(
    string name,
    TimeSpan pause,
    Func<CancellationToken, Task> work,
    TimeProvider clock,
    params IFeature<FirstRuns>[] features
) : IngredientEnvelope(
    new AsIngredient(builder =>
    {
        RefuseUselessPause(name, pause);
        var firstRun = FirstRun(features, builder.Environment);
        builder.Services.AddSingleton<IHostedService>(services =>
            new RepeatedWork(
                cancel => WaitForFirstRun(firstRun, clock, cancel),
                cancel =>
                    RunOrLogFailure(
                        name,
                        work,
                        services.GetRequiredService<ILogger<Cycle>>(),
                        cancel
                    ),
                cancel => Task.Delay(pause, clock, cancel),
                services.GetRequiredService<IHostApplicationLifetime>()
            )
        );
    })
)
{
    private const int MIN_PAUSE_MILLISECONDS = 1;
    private const int MAX_PAUSE_DAYS = 49;

    private readonly string name = name;
    private readonly Func<CancellationToken, Task> work = work;
    private readonly (TimeSpan Span, TimeProvider Clock) pause = (pause, clock);
    private readonly IFeature<FirstRuns>[] features = features;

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
        cycle.pause.Span,
        cycle.work,
        cycle.pause.Clock,
        [.. cycle.features, .. features]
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
        await Task.Delay(
            TimeUntil(moment, clock),
            clock,
            cancel
        );
        while (IsJustAhead(moment, clock))
            await Task.Delay(
                TimeUntil(moment, clock),
                clock,
                cancel
            );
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
            LogOrPrint(name, exception, logger);
        }
    }

    private static void LogOrPrint(string name, Exception exception, ILogger logger)
    {
        try
        {
            logger.LogError(exception, "A run of the cycle {Cycle} failed.", name);
        }
        catch (Exception logFailure)
        {
            Console.Error.WriteLine($"A run of the cycle {name} failed. {exception}");
            Console.Error.WriteLine($"Its log failed too. {logFailure}");
        }
    }

    private sealed class RepeatedWork(
        Func<CancellationToken, Task> waitAtFirst,
        Func<CancellationToken, Task> run,
        Func<CancellationToken, Task> wait,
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
                    await run(cancel);
                    await wait(cancel);
                }
            }
            catch (OperationCanceledException) when (cancel.IsCancellationRequested)
            { }
        }
    }
}
