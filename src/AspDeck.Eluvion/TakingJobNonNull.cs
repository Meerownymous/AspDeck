using AspDeck.Null;
using Eluvion;
using Eluvion.UseCase;

namespace AspDeck.Eluvion;

/// <summary>
/// Work that runs a use case with a wish made of each job.
/// </summary>
// If the use case refuses a wish, the run fails. Its exception only names the class of the refusal, because the content can
// be a part of the job.
public sealed class TakingJobNonNull<TJob, TWish, TOutcome>(
    IUseCase<TWish, TOutcome> useCase,
    Func<TJob, TWish> jobAsWish
) : NonNullEnvelope<Func<TJob, CancellationToken, Task>>(() =>
    async (job, cancel) =>
        new UnrefusedNonNull<TOutcome>(
            await useCase.Yield(
                jobAsWish(job),
                cancel
            ),
            refusal => refusal.Kind
        ).Value()
);

/// <summary>
/// Smarts that make the wish of a use case from a job.
/// </summary>
public static partial class TakingSmarts
{
    /// <summary>
    /// Work that runs the use case with the wish that the function makes of each job.
    /// </summary>
    public static TakingJobNonNull<TJob, TWish, TOutcome> Taking<TJob, TWish, TOutcome>(
        this IUseCase<TWish, TOutcome> useCase,
        Func<TJob, TWish> jobAsWish
    ) =>
        new TakingJobNonNull<TJob, TWish, TOutcome>(useCase, jobAsWish);
}
