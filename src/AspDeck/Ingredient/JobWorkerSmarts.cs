using AspDeck.Feature;

namespace AspDeck.Ingredient;

/// <summary>
/// Smarts that set an option of a job worker.
/// </summary>
public static class JobWorkerSmarts
{
    /// <summary>
    /// Worker that tries a failed job again behind each pause.
    /// </summary>
    public static JobWorker<TJob> WithRetries<TJob>(this JobWorker<TJob> worker, IEnumerable<TimeSpan> pauses) =>
        new JobWorker<TJob>(worker, new Retries(pauses));

    /// <summary>
    /// Worker whose pauses between tries depend on the exception.
    /// </summary>
    public static JobWorker<TJob> WithRetries<TJob>(
        this JobWorker<TJob> worker,
        Func<Exception, IEnumerable<TimeSpan>> failureAsPauses
    ) =>
        new JobWorker<TJob>(worker, new Retries(failureAsPauses));

    /// <summary>
    /// Worker that does its jobs on one server at a time.
    /// </summary>
    public static JobWorker<TJob> WithTurns<TJob>(this JobWorker<TJob> worker, ITurns turns) =>
        new JobWorker<TJob>(worker, new TurnTaking(turns));
}
