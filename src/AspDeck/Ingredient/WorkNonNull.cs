using System.Runtime.CompilerServices;
using AspDeck.Null;

namespace AspDeck.Ingredient;

/// <summary>
/// Work of a cycle without an outcome.
/// </summary>
public sealed class WorkNonNull(Func<CancellationToken, Task> work)
    : NonNullEnvelope<Func<CancellationToken, Task>>(() => work)
{
    /// <summary>
    /// Work that gets no cancellation signal.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public WorkNonNull(Func<Task> work) : this(_ => work())
    { }

    /// <summary>
    /// Work that returns a ValueTask.
    /// </summary>
    [OverloadResolutionPriority(-2)]
    public WorkNonNull(Func<ValueTask> work) : this(_ =>
        work()
            .AsTask()
    )
    { }

    /// <summary>
    /// Work that is done when the function returns.
    /// </summary>
    [OverloadResolutionPriority(-3)]
    public WorkNonNull(Action work) : this(_ =>
    {
        work();
        return Task.CompletedTask;
    })
    { }
}

/// <summary>
/// Work of a cycle that throws if its outcome is a refusal.
/// </summary>
// The exception shows the content of the refusal.
public sealed class WorkNonNull<TOutcome>(Func<Func<CancellationToken, Task<TOutcome>>> startAsWork)
    : NonNullEnvelope<Func<CancellationToken, Task>>(() =>
    {
        var work = startAsWork();
        return
            async cancel =>
                new UnrefusedNonNull<TOutcome>(
                    await work(cancel),
                    refusal => refusal.Content
                ).Value();
    })
{
    /// <summary>
    /// Work that is made when somebody asks for it.
    /// </summary>
    public WorkNonNull(INonNull<Func<CancellationToken, Task<TOutcome>>> work) : this(work.Value)
    { }

    /// <summary>
    /// Work made of the given function.
    /// </summary>
    public WorkNonNull(Func<CancellationToken, Task<TOutcome>> work) : this(() => work)
    { }

    /// <summary>
    /// Work that gets no cancellation signal.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public WorkNonNull(Func<Task<TOutcome>> work) : this(_ => work())
    { }

    /// <summary>
    /// Work that returns a ValueTask.
    /// </summary>
    [OverloadResolutionPriority(-2)]
    public WorkNonNull(Func<ValueTask<TOutcome>> work) : this(_ =>
        work()
            .AsTask()
    )
    { }

    /// <summary>
    /// Work that is done when the function returns.
    /// </summary>
    [OverloadResolutionPriority(-3)]
    public WorkNonNull(Func<TOutcome> work) : this(_ => Task.FromResult(work()))
    { }
}
