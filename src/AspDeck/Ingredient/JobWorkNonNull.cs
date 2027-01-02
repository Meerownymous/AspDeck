using System.Runtime.CompilerServices;
using AspDeck.Null;

namespace AspDeck.Ingredient;

/// <summary>
/// Work on each job without an outcome.
/// </summary>
public sealed class JobWorkNonNull<TJob>(Func<TJob, CancellationToken, Task> work)
    : NonNullEnvelope<Func<TJob, CancellationToken, Task>>(() => work)
{
    /// <summary>
    /// Work that gets no cancellation signal.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public JobWorkNonNull(Func<TJob, Task> work) : this((job, _) => work(job))
    { }

    /// <summary>
    /// Work that returns a ValueTask.
    /// </summary>
    [OverloadResolutionPriority(-2)]
    public JobWorkNonNull(Func<TJob, ValueTask> work) : this((job, _) =>
        work(job)
            .AsTask()
    )
    { }

    /// <summary>
    /// Work that is done when the function returns.
    /// </summary>
    [OverloadResolutionPriority(-3)]
    public JobWorkNonNull(Action<TJob> work) : this((job, _) =>
    {
        work(job);
        return Task.CompletedTask;
    })
    { }
}

/// <summary>
/// Work on each job that throws if its outcome is a refusal.
/// </summary>
// The exception only names the class of the refusal, because the content can be a part of the job.
public sealed class JobWorkNonNull<TJob, TOutcome>(Func<TJob, CancellationToken, Task<TOutcome>> work)
    : NonNullEnvelope<Func<TJob, CancellationToken, Task>>(() =>
        async (job, cancel) =>
            new UnrefusedNonNull<TOutcome>(
                await work(job, cancel),
                refusal => refusal.Kind
            ).Value()
    )
{
    /// <summary>
    /// Work that is made for each job.
    /// </summary>
    public JobWorkNonNull(INonNull<Func<TJob, CancellationToken, Task<TOutcome>>> work) : this((job, cancel) =>
        work.Value()(job, cancel)
    )
    { }

    /// <summary>
    /// Work that gets no cancellation signal.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public JobWorkNonNull(Func<TJob, Task<TOutcome>> work) : this((job, _) => work(job))
    { }

    /// <summary>
    /// Work that returns a ValueTask.
    /// </summary>
    [OverloadResolutionPriority(-2)]
    public JobWorkNonNull(Func<TJob, ValueTask<TOutcome>> work) : this((job, _) =>
        work(job)
            .AsTask()
    )
    { }

    /// <summary>
    /// Work that is done when the function returns.
    /// </summary>
    [OverloadResolutionPriority(-3)]
    public JobWorkNonNull(Func<TJob, TOutcome> work) : this((job, _) =>
        Task.FromResult(work(job))
    )
    { }
}
