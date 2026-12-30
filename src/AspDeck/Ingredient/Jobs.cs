using System.Runtime.CompilerServices;
using AspDeck.Feature;
using AspDeck.Retry;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RetryRule = System.Func<System.Exception, System.Collections.Generic.IEnumerable<System.TimeSpan>>;
using TurnFeature = AspDeck.IFeature<System.Collections.Generic.IList<AspDeck.ITurns>>;

namespace AspDeck.Ingredient;

/// <summary>
/// Waiting jobs of one kind, done one after another.
/// </summary>
// An app asks for due ones as soon as it has started, and again after the pause if there are none.
// A job ends once its work is done, so a job that a stop or a crash cuts off runs again.
// A job that throws gets 14 tries with growing pauses, or those a feature gives. The others go on meanwhile.
// Of two such features the last one counts.
// A job whose next pause is below a millisecond or above 49 days fails for good.
// If the storage fails, the log has an error, and the next question comes after the pause.
// If the storage cannot take the outcome of a job, the app hands it over again after the pause, ahead of other jobs.
// With turns, a server takes the turn named after the jobs, does the due ones and gives the turn back.
// A pause below a millisecond or above 49 days throws as the app is configured.
public sealed class Jobs<TJob> : IngredientEnvelope
{
    private const int PAUSE_SECONDS = 5;
    private const int MIN_RETRY_PAUSE_MILLISECONDS = 1;
    private const int MAX_RETRY_PAUSE_DAYS = 49;

    private readonly string name;
    private readonly (IBacklog<TJob> Backlog, Func<TJob, CancellationToken, Task> Work) duty;
    private readonly (TimeSpan Pause, TimeProvider Clock) timing;
    private readonly (IFeature<IList<RetryRule>>[] Retries, TurnFeature[] Turns) features;

    private Jobs(
        string name,
        (IBacklog<TJob> Backlog, Func<TJob, CancellationToken, Task> Work) duty,
        (TimeSpan Pause, TimeProvider Clock) timing,
        (IFeature<IList<RetryRule>>[] Retries, TurnFeature[] Turns) features
    ) : base(
        new JoinedIngredient(
            new VerifiedPause($"work on the jobs {name}", timing.Pause),
            new AsIngredient(builder =>
            {
                var failureAsPauses = LastRule(features.Retries, builder.Environment);
                new TurnTakingWork(
                    ($"work on the jobs {name}", $"jobs {name}"),
                    (timing.Pause, TimeSpan.Zero, timing.Clock),
                    features.Turns,
                    services => services.GetRequiredService<ILogger<Jobs<TJob>>>(),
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
    /// Jobs timed by the given clock.
    /// </summary>
    public Jobs(
        string name,
        IBacklog<TJob> backlog,
        Func<TJob, CancellationToken, Task> work,
        TimeSpan pause,
        TimeProvider clock,
        params IFeature<IList<RetryRule>>[] features
    ) : this(
        name,
        (backlog, work),
        (pause, clock),
        (features, [])
    )
    { }

    /// <summary>
    /// Jobs timed by the clock of the machine.
    /// </summary>
    public Jobs(
        string name,
        IBacklog<TJob> backlog,
        Func<TJob, CancellationToken, Task> work,
        TimeSpan pause,
        params IFeature<IList<RetryRule>>[] features
    ) : this(
        name,
        backlog,
        work,
        pause,
        TimeProvider.System,
        features
    )
    { }

    /// <summary>
    /// Jobs with a pause of five seconds.
    /// </summary>
    public Jobs(
        string name,
        IBacklog<TJob> backlog,
        Func<TJob, CancellationToken, Task> work,
        params IFeature<IList<RetryRule>>[] features
    ) : this(
        name,
        backlog,
        work,
        TimeSpan.FromSeconds(PAUSE_SECONDS),
        features
    )
    { }

    /// <summary>
    /// Jobs whose work gets no signal of a stop.
    /// </summary>
    public Jobs(
        string name,
        IBacklog<TJob> backlog,
        Func<TJob, Task> work,
        params IFeature<IList<RetryRule>>[] features
    ) : this(
        name,
        backlog,
        (job, _) => work(job),
        features
    )
    { }

    /// <summary>
    /// Jobs whose work gives a ValueTask.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public Jobs(
        string name,
        IBacklog<TJob> backlog,
        Func<TJob, ValueTask> work,
        params IFeature<IList<RetryRule>>[] features
    ) : this(
        name,
        backlog,
        (job, _) => work(job).AsTask(),
        features
    )
    { }

    /// <summary>
    /// Jobs whose work is done as the function returns.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public Jobs(
        string name,
        IBacklog<TJob> backlog,
        Action<TJob> work,
        params IFeature<IList<RetryRule>>[] features
    ) : this(
        name,
        backlog,
        (job, _) =>
        {
            work(job);
            return Task.CompletedTask;
        },
        features
    )
    { }

    /// <summary>
    /// Jobs done on one server at a time, with the given pause.
    /// </summary>
    public Jobs(
        string name,
        IBacklog<TJob> backlog,
        Func<TJob, CancellationToken, Task> work,
        TimeSpan pause,
        ITurns turns
    ) : this(
        new Jobs<TJob>(name, backlog, work, pause),
        new TurnTaking(turns)
    )
    { }

    /// <summary>
    /// Jobs done on one server at a time, with a pause of five seconds.
    /// </summary>
    public Jobs(
        string name,
        IBacklog<TJob> backlog,
        Func<TJob, CancellationToken, Task> work,
        ITurns turns
    ) : this(
        new Jobs<TJob>(name, backlog, work),
        new TurnTaking(turns)
    )
    { }

    /// <summary>
    /// Jobs done on one server at a time, whose work gets no signal of a stop.
    /// </summary>
    public Jobs(
        string name,
        IBacklog<TJob> backlog,
        Func<TJob, Task> work,
        ITurns turns
    ) : this(
        new Jobs<TJob>(name, backlog, work),
        new TurnTaking(turns)
    )
    { }

    /// <summary>
    /// Jobs done on one server at a time, whose work gives a ValueTask.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public Jobs(
        string name,
        IBacklog<TJob> backlog,
        Func<TJob, ValueTask> work,
        ITurns turns
    ) : this(
        new Jobs<TJob>(name, backlog, work),
        new TurnTaking(turns)
    )
    { }

    /// <summary>
    /// Jobs done on one server at a time, whose work is done as the function returns.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public Jobs(
        string name,
        IBacklog<TJob> backlog,
        Action<TJob> work,
        ITurns turns
    ) : this(
        new Jobs<TJob>(name, backlog, work),
        new TurnTaking(turns)
    )
    { }

    /// <summary>
    /// The given jobs with further features.
    /// </summary>
    public Jobs(Jobs<TJob> jobs, params IFeature<IList<RetryRule>>[] features) : this(
        jobs.name,
        jobs.duty,
        jobs.timing,
        ([.. jobs.features.Retries, .. features], jobs.features.Turns)
    )
    { }

    /// <summary>
    /// The given jobs, done on one server at a time.
    /// </summary>
    // Of two such features the last one counts.
    public Jobs(Jobs<TJob> jobs, TurnFeature turns) : this(
        jobs.name,
        jobs.duty,
        jobs.timing,
        (jobs.features.Retries, [.. jobs.features.Turns, turns])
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
        (IBacklog<TJob> Backlog, Func<TJob, CancellationToken, Task> Work) duty,
        RetryRule failureAsPauses,
        (TimeSpan Pause, TimeProvider Clock) timing,
        ILogger logger
    ) =>
        async (cancel, appStop) =>
        {
            var dueJobs = await DueJobsOrNone(name, duty.Backlog, logger, cancel);
            foreach (var dueJob in dueJobs.TakeWhile(_ => cancel.IsCancellationRequested is false))
            {
                var note = await DoJob(name, duty, failureAsPauses, dueJob, logger, cancel);
                await StoreNote(name, note, timing, logger, appStop);
            }
            return dueJobs.Count == 0 ? timing.Pause : TimeSpan.Zero;
        };

    private static async Task<IReadOnlyList<DueJob<TJob>>> DueJobsOrNone(
        string name,
        IBacklog<TJob> backlog,
        ILogger logger,
        CancellationToken cancel
    )
    {
        IReadOnlyList<DueJob<TJob>> dueJobs = [];
        try
        {
            dueJobs =
            [
                .. await backlog.DueJobs(cancel)
            ];
        }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested)
        { }
        catch (Exception exception)
        {
            logger.LogError(exception, "The work on the jobs {Jobs} could not ask for due jobs.", name);
        }
        return dueJobs;
    }

    private static async Task<Func<Task>> DoJob(
        string name,
        (IBacklog<TJob> Backlog, Func<TJob, CancellationToken, Task> Work) duty,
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
            note = () => duty.Backlog.End(dueJob.Job);
        }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested)
        { }
        catch (Exception exception) when (cancel.IsCancellationRequested)
        {
            logger.LogWarning(exception, "One of the jobs {Jobs} was cut off by the signal to stop.", name);
        }
        catch (Exception exception)
        {
            var failedTries = dueJob.FailedTries + 1;
            var nextPauses = NextPauseOrNone(name, () => failureAsPauses(exception), dueJob.FailedTries, logger);
            LogFailure(name, exception, failedTries, nextPauses, logger);
            note =
                nextPauses is [var pause]
                    ? () => duty.Backlog.Postpone(dueJob.Job, failedTries, pause)
                    : () => duty.Backlog.Fail(dueJob.Job);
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
            logger.LogError(exception, "The work on the jobs {Jobs} could not tell when to try a job again.", name);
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
                "One of the jobs {Jobs} failed at try {Try}. The next one comes after {Pause}.",
                name,
                failedTries,
                pause
            );
        else
            logger.LogError(
                exception,
                "One of the jobs {Jobs} failed at try {Try}, its last one.",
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
            logger.LogError(exception, "The work on the jobs {Jobs} could not note how a job ended.", name);
        }
        return stored;
    }
}
