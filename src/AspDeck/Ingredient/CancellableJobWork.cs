using System.Runtime.CompilerServices;
using AspDeck.Scalar;

namespace AspDeck.Ingredient;

/// <summary>
/// Work on a job that takes a cancellation signal and has no outcome.
/// </summary>
public sealed class CancellableJobWork<TJob>(Func<TJob, CancellationToken, Task> work)
    : ScalarEnvelope<Func<TJob, CancellationToken, Task>>(() => work)
{
    /// <summary>
    /// Work that gets no cancellation signal.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public CancellableJobWork(Func<TJob, Task> work) : this((job, _) => work(job))
    { }

    /// <summary>
    /// Work that returns a ValueTask.
    /// </summary>
    [OverloadResolutionPriority(-2)]
    public CancellableJobWork(Func<TJob, ValueTask> work) : this((job, _) =>
        work(job)
            .AsTask()
    )
    { }

    /// <summary>
    /// Work that is done when the function returns.
    /// </summary>
    [OverloadResolutionPriority(-3)]
    public CancellableJobWork(Action<TJob> work) : this((job, _) =>
    {
        work(job);
        return Task.CompletedTask;
    })
    { }
}
