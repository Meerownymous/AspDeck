namespace AspDeck.Tests.Job;

/// <summary>
/// Backlog made of functions.
/// </summary>
public sealed class AsBacklog<TJob>(
    Func<CancellationToken, Task<IReadOnlyList<DueJob<TJob>>>> cancelAsDueJobs,
    Func<TJob, CancellationToken, Task> end,
    Func<TJob, int, TimeSpan, CancellationToken, Task> postpone,
    Func<TJob, CancellationToken, Task> fail
) : IBacklog<TJob>
{
    /// <summary>
    /// The given backlog, but with another function that ends a job.
    /// </summary>
    public AsBacklog(IBacklog<TJob> backlog, Func<TJob, CancellationToken, Task> end) : this(
        backlog.DueJobs,
        end,
        backlog.Postpone,
        backlog.Fail
    )
    { }

    /// <summary>
    /// The given backlog, but with another function that gives the due jobs.
    /// </summary>
    public AsBacklog(
        IBacklog<TJob> backlog,
        Func<CancellationToken, Task<IReadOnlyList<DueJob<TJob>>>> cancelAsDueJobs
    ) : this(
        cancelAsDueJobs,
        backlog.End,
        backlog.Postpone,
        backlog.Fail
    )
    { }

    public Task<IReadOnlyList<DueJob<TJob>>> DueJobs(CancellationToken cancel = default) => cancelAsDueJobs(cancel);

    public Task End(TJob job, CancellationToken cancel = default) => end(job, cancel);

    public Task Postpone(TJob job, int failedTries, TimeSpan pause, CancellationToken cancel = default) =>
        postpone(job, failedTries, pause, cancel);

    public Task Fail(TJob job, CancellationToken cancel = default) => fail(job, cancel);
}
