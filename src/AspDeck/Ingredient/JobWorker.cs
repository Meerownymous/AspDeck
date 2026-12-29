using AspDeck.Host;
using AspDeck.LogLine;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AspDeck.Ingredient;

/// <summary>
/// Worker that does the waiting jobs of one kind, one after another.
/// </summary>
// It asks for due jobs as soon as the app has started, and again after the pause if there are none.
// A job ends once its work is done, so a job that a stop or a crash cuts off runs again.
// A job that throws gets ten tries, a minute apart. The others go on meanwhile.
// If the storage fails, the log has an error, and the worker asks again after the pause.
// If the storage cannot take the outcome of a job, the worker hands it over again after the pause, ahead of other jobs.
// It throws as it is configured with a pause below a millisecond or above 49 days.
public sealed class JobWorker<TJob>(
    string name,
    IJobs<TJob> jobs,
    Func<TJob, CancellationToken, Task> work,
    TimeSpan pause,
    TimeProvider clock
) : IngredientEnvelope(
    new JoinedIngredient(
        new VerifiedPause($"job worker {name}", pause),
        new AsIngredient(builder =>
            builder.Services.AddSingleton<IHostedService>(services =>
                new RepeatedWork(
                    _ => Task.CompletedTask,
                    WorkAsNextPause(
                        name,
                        jobs,
                        work,
                        (pause, clock),
                        new FallbackPrintingLogger(services.GetRequiredService<ILogger<JobWorker<TJob>>>())
                    ),
                    clock,
                    services.GetRequiredService<IHostApplicationLifetime>()
                )
            )
        )
    )
)
{
    private const int PAUSE_SECONDS = 5;
    private const int MAX_TRIES = 10;
    private const int RETRY_PAUSE_MINUTES = 1;

    /// <summary>
    /// Worker by the clock of the machine.
    /// </summary>
    public JobWorker(string name, IJobs<TJob> jobs, Func<TJob, CancellationToken, Task> work, TimeSpan pause) : this(
        name,
        jobs,
        work,
        pause,
        TimeProvider.System
    )
    { }

    /// <summary>
    /// Worker that asks for jobs every five seconds.
    /// </summary>
    public JobWorker(string name, IJobs<TJob> jobs, Func<TJob, CancellationToken, Task> work) : this(
        name,
        jobs,
        work,
        TimeSpan.FromSeconds(PAUSE_SECONDS)
    )
    { }

    /// <summary>
    /// Worker whose work gets no signal of a stop.
    /// </summary>
    public JobWorker(string name, IJobs<TJob> jobs, Func<TJob, Task> work) : this(
        name,
        jobs,
        (job, _) => work(job)
    )
    { }

    private static Func<CancellationToken, Task<TimeSpan>> WorkAsNextPause(
        string name,
        IJobs<TJob> jobs,
        Func<TJob, CancellationToken, Task> work,
        (TimeSpan Pause, TimeProvider Clock) timing,
        ILogger logger
    ) =>
        async cancel =>
        {
            var dueJobs = await DueJobsOrNone(name, jobs, logger, cancel);
            foreach (var dueJob in dueJobs.TakeWhile(_ => cancel.IsCancellationRequested is false))
            {
                var note = await DoJob(name, jobs, work, dueJob, logger, cancel);
                await StoreNote(name, note, timing, logger, cancel);
            }
            return dueJobs.Count == 0 ? timing.Pause : TimeSpan.Zero;
        };

    private static async Task<IReadOnlyList<DueJob<TJob>>> DueJobsOrNone(
        string name,
        IJobs<TJob> jobs,
        ILogger logger,
        CancellationToken cancel
    )
    {
        IReadOnlyList<DueJob<TJob>> dueJobs = [];
        try
        {
            dueJobs =
            [
                .. await jobs.DueJobs(cancel)
            ];
        }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested)
        { }
        catch (Exception exception)
        {
            logger.LogError(exception, "The job worker {JobWorker} could not ask for its jobs.", name);
        }
        return dueJobs;
    }

    private static async Task<Func<Task>> DoJob(
        string name,
        IJobs<TJob> jobs,
        Func<TJob, CancellationToken, Task> work,
        DueJob<TJob> dueJob,
        ILogger logger,
        CancellationToken cancel
    )
    {
        var note = () => Task.CompletedTask;
        try
        {
            await work(dueJob.Job, cancel);
            note = () => jobs.End(dueJob.Job);
        }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested)
        { }
        catch (Exception exception) when (cancel.IsCancellationRequested)
        {
            logger.LogWarning(exception, "A job of the job worker {JobWorker} was cut off by the stop.", name);
        }
        catch (Exception exception)
        {
            var isLastTry = dueJob.FailedTries + 1 >= MAX_TRIES;
            logger.Log(
                isLastTry ? LogLevel.Error : LogLevel.Warning,
                exception,
                "A job of the job worker {JobWorker} failed at try {Try} of {MaxTries}.",
                name,
                dueJob.FailedTries + 1,
                MAX_TRIES
            );
            note =
                isLastTry
                    ? () => jobs.Fail(dueJob.Job)
                    : () =>
                        jobs.Postpone(
                            dueJob.Job,
                            dueJob.FailedTries + 1,
                            TimeSpan.FromMinutes(RETRY_PAUSE_MINUTES)
                        );
        }
        return note;
    }

    private static async Task StoreNote(
        string name,
        Func<Task> note,
        (TimeSpan Pause, TimeProvider Clock) timing,
        ILogger logger,
        CancellationToken cancel
    )
    {
        var stored = await TryStoreNote(name, note, logger);
        while (stored is false && cancel.IsCancellationRequested is false)
        {
            await Task
                .Delay(timing.Pause, timing.Clock, cancel)
                .ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            stored = await TryStoreNote(name, note, logger);
        }
    }

    private static async Task<bool> TryStoreNote(string name, Func<Task> note, ILogger logger)
    {
        var stored = false;
        try
        {
            await note();
            stored = true;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "The job worker {JobWorker} could not note how a job ended.", name);
        }
        return stored;
    }
}
