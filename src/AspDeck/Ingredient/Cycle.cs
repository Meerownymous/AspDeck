using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AspDeck.Ingredient;

/// <summary>
/// Work an app repeats after a fixed pause.
/// </summary>
// The first run comes as soon as the app has started.
// The pause begins as the work ends.
// A run that throws is an error in the log, and the next one comes.
// As the app stops, the work gets a signal and a pause ends.
// The app waits for the work by its ShutdownTimeout.
// It throws as it is configured with a pause below a millisecond or above 49 days.
public sealed class Cycle(
    string name,
    TimeSpan pause,
    Func<CancellationToken, Task> work,
    TimeProvider clock
) : IngredientEnvelope(
    new AsIngredient(builder =>
    {
        RefuseUselessPause(name, pause);
        builder.Services.AddSingleton<IHostedService>(services =>
            new RepeatedWork(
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

    /// <summary>
    /// Cycle by the clock of the machine.
    /// </summary>
    public Cycle(string name, TimeSpan pause, Func<CancellationToken, Task> work) : this(
        name,
        pause,
        work,
        TimeProvider.System
    )
    { }

    /// <summary>
    /// Cycle whose work gets no signal of a stop.
    /// </summary>
    public Cycle(string name, TimeSpan pause, Func<Task> work) : this(name, pause, _ => work())
    { }

    /// <summary>
    /// Cycle whose work is done as the function returns.
    /// </summary>
    public Cycle(string name, TimeSpan pause, Action work) : this(
        name,
        pause,
        _ =>
        {
            work();
            return Task.CompletedTask;
        }
    )
    { }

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
