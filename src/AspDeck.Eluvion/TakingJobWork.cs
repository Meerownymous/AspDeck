using AspDeck.Scalar;
using Eluvion;
using Eluvion.UseCase;

namespace AspDeck.Eluvion;

/// <summary>
/// Work that runs a use case with a wish made of each job.
/// </summary>
public sealed class TakingJobWork<TJob, TWish, TOutcome>(
    IUseCase<TWish, TOutcome> useCase,
    Func<TJob, TWish> jobAsWish
) : ScalarEnvelope<Func<TJob, CancellationToken, Task<TOutcome>>>(() =>
    (job, cancel) =>
        useCase.Yield(
            jobAsWish(job),
            cancel
        )
);

/// <summary>
/// Smarts that make the wish of a use case from a job.
/// </summary>
public static partial class TakingSmarts
{
    /// <summary>
    /// Work that runs the use case with the wish that the function makes of each job.
    /// </summary>
    public static TakingJobWork<TJob, TWish, TOutcome> Taking<TJob, TWish, TOutcome>(
        this IUseCase<TWish, TOutcome> useCase,
        Func<TJob, TWish> jobAsWish
    ) =>
        new TakingJobWork<TJob, TWish, TOutcome>(useCase, jobAsWish);
}
