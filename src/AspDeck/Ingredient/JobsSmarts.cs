using AspDeck.Feature;

namespace AspDeck.Ingredient;

/// <summary>
/// Smarts that set an option of jobs.
/// </summary>
public static class JobsSmarts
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
