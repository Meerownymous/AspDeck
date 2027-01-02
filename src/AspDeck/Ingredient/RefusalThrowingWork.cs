using System.Runtime.CompilerServices;
using AspDeck.Scalar;

namespace AspDeck.Ingredient;

/// <summary>
/// Work that throws if its outcome is a refusal.
/// </summary>
// The exception shows the content of the refusal.
public sealed class RefusalThrowingWork<TOutcome>(Func<Func<CancellationToken, Task<TOutcome>>> startAsWork)
    : ScalarEnvelope<Func<CancellationToken, Task>>(() =>
    {
        var work = startAsWork();
        return
            async cancel =>
                new UnrefusedOutcome<TOutcome>(
                    await work(cancel),
                    refusal => refusal.Content
                ).Value();
    })
{
    /// <summary>
    /// Work that is made when somebody asks for it.
    /// </summary>
    public RefusalThrowingWork(IScalar<Func<CancellationToken, Task<TOutcome>>> work) : this(work.Value)
    { }

    /// <summary>
    /// Work made of the given function.
    /// </summary>
    public RefusalThrowingWork(Func<CancellationToken, Task<TOutcome>> work) : this(() => work)
    { }

    /// <summary>
    /// Work that gets no cancellation signal.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public RefusalThrowingWork(Func<Task<TOutcome>> work) : this(_ => work())
    { }

    /// <summary>
    /// Work that returns a ValueTask.
    /// </summary>
    [OverloadResolutionPriority(-2)]
    public RefusalThrowingWork(Func<ValueTask<TOutcome>> work) : this(_ =>
        work()
            .AsTask()
    )
    { }

    /// <summary>
    /// Work that is done when the function returns.
    /// </summary>
    [OverloadResolutionPriority(-3)]
    public RefusalThrowingWork(Func<TOutcome> work) : this(_ => Task.FromResult(work()))
    { }
}
