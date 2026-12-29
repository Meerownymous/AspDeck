using Microsoft.AspNetCore.Http;
using OneOf;

namespace AspDeck.Eluvion;

/// <summary>
/// Smart that answers with the outcome of a use case.
/// </summary>
public static class RespondingSmarts
{
    /// <summary>
    /// Answer with a result for each of two outcomes, in their order.
    /// </summary>
    public static IHttpAnswer Responding<TWish, TCase0, TCase1, TResult0, TResult1>(
        this TakingUseCase<TWish, OneOf<TCase0, TCase1>> useCase,
        Func<TCase0, TResult0> firstOutcomeAsResult,
        Func<TCase1, TResult1> secondOutcomeAsResult
    )
        where TResult0 : IResult
        where TResult1 : IResult =>
        new RespondingResultHttpAnswer<TCase0, TCase1, TResult0, TResult1>(
            useCase,
            firstOutcomeAsResult,
            secondOutcomeAsResult
        );
}
