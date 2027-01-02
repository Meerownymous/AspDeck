using System.Runtime.CompilerServices;
using AspDeck.Feature;
using AspDeck.Null;
using AspDeck.Retry;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RetryRule = System.Func<System.Exception, System.Collections.Generic.IEnumerable<System.TimeSpan>>;
using ParallelFeature = AspDeck.IFeature<System.Collections.Generic.IList<int>>;
using TurnFeature = AspDeck.IFeature<System.Collections.Generic.IList<AspDeck.ITurns>>;

namespace AspDeck.Ingredient;

/// <summary>
/// Waiting jobs of one kind, done one after another or several at once.
/// </summary>
// An app asks for due jobs as soon as it has started, and again after the pause if there are none. A job only ends when its
// work is done, so a job that is cut off by a stop or a crash runs again. A job that throws gets 14 tries with growing
// pauses, or the tries that a feature sets. The other jobs go on in the meantime. If there are two of these features, the
// last one wins. A job fails for good if its next pause is below a millisecond or above 49 days. If several jobs run at
// once, a slow job doesn't hold up the others, and the order isn't kept. If the storage fails, the error is logged, and the
// app asks again after the pause or when a running job ends. If the storage can't save the outcome of a job, the app tries
// to save it again after the pause, before it does other jobs. With turns, a server takes the turn named after the jobs,
// does the due jobs and gives the turn back. A pause below a millisecond or above 49 days throws during configuration.
// Fewer than one job at once throws too.
public sealed class Jobs<TJob> : IngredientEnvelope
{
    private const int PAUSE_SECONDS = 5;
    private const int MIN_RETRY_PAUSE_MILLISECONDS = 1;
    private const int MAX_RETRY_PAUSE_DAYS = 49;

    private readonly string name;
    private readonly (IBacklog<TJob> Backlog, Func<TJob, CancellationToken, Task> Work) duty;
    private readonly (TimeSpan Pause, TimeProvider Clock) timing;
    private readonly (IFeature<IList<RetryRule>>[] Retries, TurnFeature[] Turns, ParallelFeature[] Parallelisms) features;

    private Jobs(
        string name,
        (IBacklog<TJob> Backlog, Func<TJob, CancellationToken, Task> Work) duty,
        (TimeSpan Pause, TimeProvider Clock) timing,
        (IFeature<IList<RetryRule>>[] Retries, TurnFeature[] Turns, ParallelFeature[] Parallelisms) features
    ) : base(
        new JoinedIngredient(
            new VerifiedPause($"work on the jobs {name}", timing.Pause),
            new AsIngredient(builder =>
            {
                var failureAsPauses = LastRule(features.Retries, builder.Environment);
                var maxJobsAtOnce = LastLimitOrThrow(name, features.Parallelisms, builder.Environment);
                new TurnTakingWork(
                    ($"work on the jobs {name}", $"jobs {name}"),
                    (timing.Pause, TimeSpan.Zero, timing.Clock),
                    features.Turns,
                    services => services.GetRequiredService<ILogger<Jobs<TJob>>>(),
                    _ => Task.CompletedTask,
                    logger =>
                        maxJobsAtOnce == 1
                            ? WorkAsNextPause(name, duty, failureAsPauses, timing, logger)
                            : ParallelRunsAsPause(name, maxJobsAtOnce, duty, failureAsPauses, timing, logger)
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
    /// Jobs that use the given clock.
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
        (features, [], [])
    )
    { }

    /// <summary>
    /// Jobs that use the system clock.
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
    /// Jobs whose work gets no cancellation signal.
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
    /// Jobs whose work returns a ValueTask.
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
        (job, _) =>
            work(job)
                .AsTask(),
        features
    )
    { }

    /// <summary>
    /// Jobs whose work is done when the function returns.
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
    /// Jobs that use the given clock and whose work is made for each job.
    /// </summary>
    public Jobs(
        string name,
        IBacklog<TJob> backlog,
        INonNull<Func<TJob, CancellationToken, Task>> work,
        TimeSpan pause,
        TimeProvider clock,
        params IFeature<IList<RetryRule>>[] features
    ) : this(
        name,
        backlog,
        (job, cancel) =>
            work.Value()(job, cancel),
        pause,
        clock,
        features
    )
    { }

    /// <summary>
    /// Jobs with the given pause, whose work is made for each job.
    /// </summary>
    public Jobs(
        string name,
        IBacklog<TJob> backlog,
        INonNull<Func<TJob, CancellationToken, Task>> work,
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
    /// Jobs with a pause of five seconds, whose work is made for each job.
    /// </summary>
    public Jobs(
        string name,
        IBacklog<TJob> backlog,
        INonNull<Func<TJob, CancellationToken, Task>> work,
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
    /// Jobs that are done on one server at a time and whose work gets no cancellation signal.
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
    /// Jobs that are done on one server at a time and whose work returns a ValueTask.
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
    /// Jobs that are done on one server at a time and whose work is done when the function returns.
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
    /// The given jobs with more features.
    /// </summary>
    public Jobs(Jobs<TJob> jobs, params IFeature<IList<RetryRule>>[] features) : this(
        jobs.name,
        jobs.duty,
        jobs.timing,
        ([.. jobs.features.Retries, .. features], jobs.features.Turns, jobs.features.Parallelisms)
    )
    { }

    /// <summary>
    /// The given jobs, done on one server at a time.
    /// </summary>
    // If there are two of these features, the last one wins.
    public Jobs(Jobs<TJob> jobs, TurnFeature turns) : this(
        jobs.name,
        jobs.duty,
        jobs.timing,
        (jobs.features.Retries, [.. jobs.features.Turns, turns], jobs.features.Parallelisms)
    )
    { }

    /// <summary>
    /// The given jobs, done several at once.
    /// </summary>
    // If there are two of these features, the last one wins.
    public Jobs(Jobs<TJob> jobs, ParallelFeature parallelism) : this(
        jobs.name,
        jobs.duty,
        jobs.timing,
        (jobs.features.Retries, jobs.features.Turns, [.. jobs.features.Parallelisms, parallelism])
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

    private static int LastLimitOrThrow(string name, ParallelFeature[] features, IHostEnvironment environment)
    {
        var limits = new List<int> { 1 };
        new JoinedFeature<IList<int>>(features)
            .Configure(limits, environment);
        return
            limits[^1] < 1
                ? throw new InvalidOperationException(
                    $"The work on the jobs {name} does {limits[^1]} jobs at once. It needs a number of one or more."
                )
                : limits[^1];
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

    private static Func<CancellationToken, CancellationToken, Task<TimeSpan>> ParallelRunsAsPause(
        string name,
        int maxJobsAtOnce,
        (IBacklog<TJob> Backlog, Func<TJob, CancellationToken, Task> Work) duty,
        RetryRule failureAsPauses,
        (TimeSpan Pause, TimeProvider Clock) timing,
        ILogger logger
    ) =>
        async (cancel, appStop) =>
        {
            var jobAsNote =
                (DueJob<TJob> dueJob) =>
                    Task.Run(() =>
                        cancel.IsCancellationRequested
                            ? Task.FromResult(() => Task.CompletedTask)
                            : DoJob(name, duty, failureAsPauses, dueJob, logger, cancel)
                    );
            var runningJobs = new List<RunningJob>();
            var waitingJobs = new Queue<DueJob<TJob>>();
            var dueJobs = await DueJobsOrNone(name, duty.Backlog, logger, cancel);
            AddNewJobs(dueJobs, runningJobs, waitingJobs);
            BeginJobs(waitingJobs, runningJobs, maxJobsAtOnce, jobAsNote, cancel);
            while (runningJobs.Count > 0)
            {
                await AwaitEndOrPause(
                    runningJobs,
                    runningJobs.Count == maxJobsAtOnce || cancel.IsCancellationRequested
                        ? Timeout.InfiniteTimeSpan
                        : timing.Pause,
                    timing.Clock
                );
                await StoreFirstNote(runningJobs, note => StoreNote(name, note, timing, logger, appStop));
                if (NeedsJobs(waitingJobs, runningJobs, maxJobsAtOnce, cancel))
                    AddNewJobs(
                        await DueJobsOrNone(name, duty.Backlog, logger, cancel),
                        runningJobs,
                        waitingJobs
                    );
                BeginJobs(waitingJobs, runningJobs, maxJobsAtOnce, jobAsNote, cancel);
            }
            return dueJobs.Count == 0 ? timing.Pause : TimeSpan.Zero;
        };

    private static bool NeedsJobs(
        Queue<DueJob<TJob>> waitingJobs,
        List<RunningJob> runningJobs,
        int maxJobsAtOnce,
        CancellationToken cancel
    ) =>
        cancel.IsCancellationRequested is false
        && waitingJobs.Count == 0
        && runningJobs.Count > 0
        && runningJobs.Count < maxJobsAtOnce
        && runningJobs.TrueForAll(run => run.Note.IsCompleted is false);

    private static void AddNewJobs(
        IReadOnlyList<DueJob<TJob>> dueJobs,
        List<RunningJob> runningJobs,
        Queue<DueJob<TJob>> waitingJobs
    )
    {
        var begunJobs =
            runningJobs
                .Select(run => run.Job)
                .ToHashSet();
        var knowsBegunJobs =
            dueJobs
                .Select(dueJob => dueJob.Job)
                .ToHashSet()
                .IsSupersetOf(begunJobs);
        foreach (var dueJob in dueJobs.Where(dueJob => knowsBegunJobs && begunJobs.Add(dueJob.Job)))
            waitingJobs.Enqueue(dueJob);
    }

    private static void BeginJobs(
        Queue<DueJob<TJob>> waitingJobs,
        List<RunningJob> runningJobs,
        int maxJobsAtOnce,
        Func<DueJob<TJob>, Task<Func<Task>>> jobAsNote,
        CancellationToken cancel
    )
    {
        while (
            runningJobs.Count < maxJobsAtOnce
            && cancel.IsCancellationRequested is false
            && waitingJobs.TryDequeue(out var dueJob)
        )
            runningJobs.Add(
                new RunningJob(
                    dueJob.Job,
                    jobAsNote(dueJob)
                )
            );
    }

    private static async Task AwaitEndOrPause(
        List<RunningJob> runningJobs,
        TimeSpan longestWait,
        TimeProvider clock
    )
    {
        using var waitEnd = new CancellationTokenSource();
        await Task.WhenAny(
            [
                .. runningJobs.Select(run => run.Note),
                Task.Delay(longestWait, clock, waitEnd.Token)
            ]
        );
        await waitEnd.CancelAsync();
    }

    private static async Task StoreFirstNote(
        List<RunningJob> runningJobs,
        Func<Func<Task>, Task> store
    )
    {
        var endedIndex = runningJobs.FindIndex(run => run.Note.IsCompleted);
        if (endedIndex >= 0)
        {
            var note = await runningJobs[endedIndex].Note;
            await store(note);
            runningJobs.RemoveAt(endedIndex);
        }
    }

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

    private sealed record RunningJob(TJob Job, Task<Func<Task>> Note);
}

/// <summary>
/// Smarts that set an option of jobs.
/// </summary>
public static partial class JobsSmarts
{
    /// <summary>
    /// Jobs that are tried again after each pause if they fail.
    /// </summary>
    public static Jobs<TJob> WithRetries<TJob>(this Jobs<TJob> jobs, IEnumerable<TimeSpan> pauses) =>
        new Jobs<TJob>(jobs, new Retries(pauses));

    /// <summary>
    /// Jobs whose pauses between tries depend on the exception.
    /// </summary>
    public static Jobs<TJob> WithRetries<TJob>(
        this Jobs<TJob> jobs,
        Func<Exception, IEnumerable<TimeSpan>> failureAsPauses
    ) =>
        new Jobs<TJob>(jobs, new Retries(failureAsPauses));

    /// <summary>
    /// Jobs done on one server at a time.
    /// </summary>
    public static Jobs<TJob> WithTurns<TJob>(this Jobs<TJob> jobs, ITurns turns) =>
        new Jobs<TJob>(jobs, new TurnTaking(turns));

    /// <summary>
    /// Jobs that run at the same time, up to the given number and in no fixed order.
    /// </summary>
    public static Jobs<TJob> AtOnce<TJob>(this Jobs<TJob> jobs, int maxJobsAtOnce) =>
        new Jobs<TJob>(jobs, new Parallelism(maxJobsAtOnce));
}
