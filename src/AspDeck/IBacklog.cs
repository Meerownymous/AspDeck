namespace AspDeck;

/// <summary>
/// Storage of the jobs of one kind.
/// </summary>
// A call that changes a job may be repeated for the same job, and then it must not change anything more. Calls from the
// same Jobs never overlap.
public interface IBacklog<TJob>
{
    /// <summary>
    /// Jobs that are due, in the order they should be done, or none.
    /// </summary>
    // It is fine to return only a few at a time. A running job stays due until it ends.
    Task<IReadOnlyList<DueJob<TJob>>> DueJobs(CancellationToken cancel = default);

    /// <summary>
    /// Ends a finished job, so it is never due again.
    /// </summary>
    Task End(TJob job, CancellationToken cancel = default);

    /// <summary>
    /// Stores how many tries have failed, and makes the job due again after the pause.
    /// </summary>
    Task Postpone(TJob job, int failedTries, TimeSpan pause, CancellationToken cancel = default);

    /// <summary>
    /// Marks a job as failed, so it is never due again.
    /// </summary>
    Task Fail(TJob job, CancellationToken cancel = default);
}
