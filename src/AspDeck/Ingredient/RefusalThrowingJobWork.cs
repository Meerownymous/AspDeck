using System.Runtime.CompilerServices;
using AspDeck.Scalar;

namespace AspDeck.Ingredient;

/// <summary>
/// Work on a job that throws if its outcome is a refusal.
/// </summary>
// The exception only names the class of the refusal, because the content can be a part of the job.
public sealed class RefusalThrowingJobWork<TJob, TOutcome>(Func<TJob, CancellationToken, Task<TOutcome>> work)
    : ScalarEnvelope<Func<TJob, CancellationToken, Task>>(() =>
        async (job, cancel) =>
            new UnrefusedOutcome<TOutcome>(
                await work(job, cancel),
                refusal => refusal.Kind
            ).Value()
    )
{
    /// <summary>
    /// Work that is made for each job.
    /// </summary>
    public RefusalThrowingJobWork(IScalar<Func<TJob, CancellationToken, Task<TOutcome>>> work) : this((job, cancel) =>
        work.Value()(job, cancel)
    )
    { }

    /// <summary>
    /// Work that gets no cancellation signal.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public RefusalThrowingJobWork(Func<TJob, Task<TOutcome>> work) : this((job, _) => work(job))
    { }

    /// <summary>
    /// Work that returns a ValueTask.
    /// </summary>
    [OverloadResolutionPriority(-2)]
    public RefusalThrowingJobWork(Func<TJob, ValueTask<TOutcome>> work) : this((job, _) =>
        work(job)
            .AsTask()
    )
    { }

    /// <summary>
    /// Work that is done when the function returns.
    /// </summary>
    [OverloadResolutionPriority(-3)]
    public RefusalThrowingJobWork(Func<TJob, TOutcome> work) : this((job, _) =>
        Task.FromResult(work(job))
    )
    { }
}
