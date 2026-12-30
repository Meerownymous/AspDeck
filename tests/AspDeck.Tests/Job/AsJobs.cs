namespace AspDeck.Tests.Job;

/// <summary>
/// Jobs made of functions.
/// </summary>
public sealed class AsJobs<TJob>(
    Func<CancellationToken, Task<IReadOnlyList<DueJob<TJob>>>> cancelAsDueJobs,
    Func<TJob, CancellationToken, Task> end,
    Func<TJob, int, TimeSpan, CancellationToken, Task> postpone,
    Func<TJob, CancellationToken, Task> fail
) : IJobs<TJob>
{
    /// <summary>
    /// The given jobs, where another function ends one.
    /// </summary>
    public AsJobs(IJobs<TJob> jobs, Func<TJob, CancellationToken, Task> end) : this(
        jobs.DueJobs,
        end,
        jobs.Postpone,
        jobs.Fail
    )
    { }

    /// <summary>
    /// The given jobs, where another function gives the due ones.
    /// </summary>
    public AsJobs(IJobs<TJob> jobs, Func<CancellationToken, Task<IReadOnlyList<DueJob<TJob>>>> cancelAsDueJobs) : this(
        cancelAsDueJobs,
        jobs.End,
        jobs.Postpone,
        jobs.Fail
    )
    { }

    public Task<IReadOnlyList<DueJob<TJob>>> DueJobs(CancellationToken cancel = default) => cancelAsDueJobs(cancel);

    public Task End(TJob job, CancellationToken cancel = default) => end(job, cancel);

    public Task Postpone(TJob job, int failedTries, TimeSpan pause, CancellationToken cancel = default) =>
        postpone(job, failedTries, pause, cancel);

    public Task Fail(TJob job, CancellationToken cancel = default) => fail(job, cancel);
}
