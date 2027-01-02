using System.Runtime.CompilerServices;
using AspDeck.Scalar;

namespace AspDeck.Ingredient;

/// <summary>
/// Work that takes a cancellation signal and has no outcome.
/// </summary>
public sealed class CancellableWork(Func<CancellationToken, Task> work)
    : ScalarEnvelope<Func<CancellationToken, Task>>(() => work)
{
    /// <summary>
    /// Work that gets no cancellation signal.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public CancellableWork(Func<Task> work) : this(_ => work())
    { }

    /// <summary>
    /// Work that returns a ValueTask.
    /// </summary>
    [OverloadResolutionPriority(-2)]
    public CancellableWork(Func<ValueTask> work) : this(_ =>
        work()
            .AsTask()
    )
    { }

    /// <summary>
    /// Work that is done when the function returns.
    /// </summary>
    [OverloadResolutionPriority(-3)]
    public CancellableWork(Action work) : this(_ =>
    {
        work();
        return Task.CompletedTask;
    })
    { }
}
