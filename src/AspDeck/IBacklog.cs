namespace AspDeck;

/// <summary>
/// Storage of the jobs of one kind.
/// </summary>
// A call that changes a job may come again for the same job, and then changes nothing more.
// Calls of one Jobs never overlap.
public interface IBacklog<TJob>
{
    /// <summary>
    /// Jobs that are due, in the order to do them, or none.
    /// </summary>
    // A few at a time will do. A running job stays due until it ends.
    Task<IReadOnlyList<DueJob<TJob>>> DueJobs(CancellationToken cancel = default);

    /// <summary>
    /// Ends a job whose work is done, so it is never due again.
    /// </summary>
    Task End(TJob job, CancellationToken cancel = default);

    /// <summary>
    /// Stores how many tries have failed, and makes the job due again after the pause.
    /// </summary>
    Task Postpone(TJob job, int failedTries, TimeSpan pause, CancellationToken cancel = default);

    /// <summary>
    /// Keeps a job as failed, so it is never due again.
    /// </summary>
    Task Fail(TJob job, CancellationToken cancel = default);
}
