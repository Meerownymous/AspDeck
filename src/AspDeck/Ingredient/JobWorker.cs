using AspDeck.Feature;
using AspDeck.Retry;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RetryRule = System.Func<System.Exception, System.Collections.Generic.IEnumerable<System.TimeSpan>>;
using TurnFeature = AspDeck.IFeature<System.Collections.Generic.IList<AspDeck.ITurns>>;

namespace AspDeck.Ingredient;

/// <summary>
/// Worker that does the waiting jobs of one kind, one after another.
/// </summary>
// It asks for due jobs as soon as the app has started, and again after the pause if there are none.
// A job ends once its work is done, so a job that a stop or a crash cuts off runs again.
// A job that throws gets ten tries with growing pauses, or those a feature gives. The others go on meanwhile.
// Of two such features the last one counts.
// A job whose next pause is below a millisecond or above 49 days fails for good.
// If the storage fails, the log has an error, and the worker asks again after the pause.
// If the storage cannot take the outcome of a job, the worker hands it over again after the pause, ahead of other jobs.
// With turns, it asks for jobs and does them while it has the turn of its name, and gives the turn back behind them.
// It throws as it is configured with a pause below a millisecond or above 49 days.
public sealed class JobWorker<TJob> : IngredientEnvelope
{
    private const int PAUSE_SECONDS = 5;
    private const int MIN_RETRY_PAUSE_MILLISECONDS = 1;
    private const int MAX_RETRY_PAUSE_DAYS = 49;

    private readonly string name;
    private readonly (IJobs<TJob> Jobs, Func<TJob, CancellationToken, Task> Work) duty;
    private readonly (TimeSpan Pause, TimeProvider Clock) timing;
    private readonly (IFeature<IList<RetryRule>>[] Retries, TurnFeature[] Turns) features;

    private JobWorker(
        string name,
        (IJobs<TJob> Jobs, Func<TJob, CancellationToken, Task> Work) duty,
        (TimeSpan Pause, TimeProvider Clock) timing,
        (IFeature<IList<RetryRule>>[] Retries, TurnFeature[] Turns) features
    ) : base(
        new JoinedIngredient(
            new VerifiedPause($"job worker {name}", timing.Pause),
            new AsIngredient(builder =>
            {
                var failureAsPauses = LastRule(features.Retries, builder.Environment);
                new TurnTakingWork(
                    ($"job worker {name}", $"job worker {name}"),
                    (timing.Pause, TimeSpan.Zero, timing.Clock),
                    features.Turns,
                    services => services.GetRequiredService<ILogger<JobWorker<TJob>>>(),
                    _ => Task.CompletedTask,
                    logger => WorkAsNextPause(name, duty, failureAsPauses, timing, logger)
                ).Configure(builder);
            })
        )
    )
    {
        this.name = name;
        this.duty = duty;
        this.timing = timing;
        this.features = features;
    }

    /// <summary>
    /// Worker by the given clock.
    /// </summary>
    public JobWorker(
        string name,
        IJobs<TJob> jobs,
        Func<TJob, CancellationToken, Task> work,
        TimeSpan pause,
        TimeProvider clock,
        params IFeature<IList<RetryRule>>[] features
    ) : this(
        name,
        (jobs, work),
        (pause, clock),
        (features, [])
    )
    { }

    /// <summary>
    /// Worker by the clock of the machine.
    /// </summary>
    public JobWorker(
        string name,
        IJobs<TJob> jobs,
        Func<TJob, CancellationToken, Task> work,
        TimeSpan pause,
        params IFeature<IList<RetryRule>>[] features
    ) : this(
        name,
        jobs,
        work,
        pause,
        TimeProvider.System,
        features
    )
    { }

    /// <summary>
    /// Worker that asks for jobs every five seconds.
    /// </summary>
    public JobWorker(
        string name,
        IJobs<TJob> jobs,
        Func<TJob, CancellationToken, Task> work,
        params IFeature<IList<RetryRule>>[] features
    ) : this(
        name,
        jobs,
        work,
        TimeSpan.FromSeconds(PAUSE_SECONDS),
        features
    )
    { }

    /// <summary>
    /// Worker whose work gets no signal of a stop.
    /// </summary>
    public JobWorker(
        string name,
        IJobs<TJob> jobs,
        Func<TJob, Task> work,
        params IFeature<IList<RetryRule>>[] features
    ) : this(
        name,
        jobs,
        (job, _) => work(job),
        features
    )
    { }

    /// <summary>
    /// The given worker with further features.
    /// </summary>
    public JobWorker(JobWorker<TJob> worker, params IFeature<IList<RetryRule>>[] features) : this(
        worker.name,
        worker.duty,
        worker.timing,
        ([.. worker.features.Retries, .. features], worker.features.Turns)
    )
    { }

    /// <summary>
    /// The given worker, on one server at a time.
    /// </summary>
    // Of two such features the last one counts.
    public JobWorker(JobWorker<TJob> worker, TurnFeature turns) : this(
        worker.name,
        worker.duty,
        worker.timing,
        (worker.features.Retries, [.. worker.features.Turns, turns])
    )
    { }

    private static RetryRule LastRule(
        IFeature<IList<RetryRule>>[] features,
        IHostEnvironment environment
    )
    {
        var rules = new List<RetryRule> { _ => new GrowingPauses() };
        new JoinedFeature<IList<RetryRule>>(features)
            .Configure(rules, environment);
        return rules[^1];
    }

    private static Func<CancellationToken, CancellationToken, Task<TimeSpan>> WorkAsNextPause(
        string name,
        (IJobs<TJob> Jobs, Func<TJob, CancellationToken, Task> Work) duty,
        RetryRule failureAsPauses,
        (TimeSpan Pause, TimeProvider Clock) timing,
        ILogger logger
    ) =>
        async (cancel, appStop) =>
        {
            var dueJobs = await DueJobsOrNone(name, duty.Jobs, logger, cancel);
            foreach (var dueJob in dueJobs.TakeWhile(_ => cancel.IsCancellationRequested is false))
            {
                var note = await DoJob(name, duty, failureAsPauses, dueJob, logger, cancel);
                await StoreNote(name, note, timing, logger, appStop);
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
        (IJobs<TJob> Jobs, Func<TJob, CancellationToken, Task> Work) duty,
        RetryRule failureAsPauses,
        DueJob<TJob> dueJob,
        ILogger logger,
        CancellationToken cancel
    )
    {
        var note = () => Task.CompletedTask;
        try
        {
            await duty.Work(dueJob.Job, cancel);
            note = () => duty.Jobs.End(dueJob.Job);
        }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested)
        { }
        catch (Exception exception) when (cancel.IsCancellationRequested)
        {
            logger.LogWarning(exception, "A job of the job worker {JobWorker} was cut off by the signal to stop.", name);
        }
        catch (Exception exception)
        {
            var failedTries = dueJob.FailedTries + 1;
            var nextPauses = NextPauseOrNone(name, () => failureAsPauses(exception), dueJob.FailedTries, logger);
            LogFailure(name, exception, failedTries, nextPauses, logger);
            note =
                nextPauses is [var pause]
                    ? () => duty.Jobs.Postpone(dueJob.Job, failedTries, pause)
                    : () => duty.Jobs.Fail(dueJob.Job);
        }
        return note;
    }

    private static IReadOnlyList<TimeSpan> NextPauseOrNone(
        string name,
        Func<IEnumerable<TimeSpan>> pauses,
        int pastPauses,
        ILogger logger
    )
    {
        IReadOnlyList<TimeSpan> nextPauses = [];
        try
        {
            nextPauses =
            [
                .. pauses()
                    .Skip(pastPauses)
                    .Take(1)
                    .Select(UsefulOrThrow)
            ];
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "The job worker {JobWorker} could not tell when to try a job again.", name);
        }
        return nextPauses;
    }

    private static TimeSpan UsefulOrThrow(TimeSpan pause) =>
        pause < TimeSpan.FromMilliseconds(MIN_RETRY_PAUSE_MILLISECONDS) || pause > TimeSpan.FromDays(MAX_RETRY_PAUSE_DAYS)
            ? throw new InvalidOperationException(
                $"The pause ahead of the next try is {pause}. "
                + $"It needs to be between {MIN_RETRY_PAUSE_MILLISECONDS} millisecond and {MAX_RETRY_PAUSE_DAYS} days."
            )
            : pause;

    private static void LogFailure(
        string name,
        Exception exception,
        int failedTries,
        IReadOnlyList<TimeSpan> nextPauses,
        ILogger logger
    )
    {
        if (nextPauses is [var pause])
            logger.LogWarning(
                exception,
                "A job of the job worker {JobWorker} failed at try {Try}. The next one comes after {Pause}.",
                name,
                failedTries,
                pause
            );
        else
            logger.LogError(
                exception,
                "A job of the job worker {JobWorker} failed at try {Try}, its last one.",
                name,
                failedTries
            );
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
