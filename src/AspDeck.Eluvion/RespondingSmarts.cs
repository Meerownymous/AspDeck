using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Http;
using OneOf;

namespace AspDeck.Eluvion;

/// <summary>
/// Smart that answers with the outcome of a use case.
/// </summary>
public static class RespondingSmarts
{
    /// <summary>
    /// Answer with a result for the only outcome.
    /// </summary>
    public static IHttpAnswer Responding<TWish, TOutcome, TResult>(
        this TakingUseCase<TWish, TOutcome> useCase,
        Func<TOutcome, TResult> outcomeAsResult
    )
        where TResult : IResult =>
        new RespondingResultHttpAnswer<TOutcome, TResult>(useCase, outcomeAsResult);

    /// <summary>
    /// Refuses a single function for several outcomes.
    /// </summary>
    [Obsolete("The use case has several outcomes. Name a function for each one, in their order.", true)]
    [OverloadResolutionPriority(1)]
    public static IHttpAnswer Responding<TWish, TOutcome>(
        this TakingUseCase<TWish, TOutcome> useCase,
        Func<TOutcome, IResult> outcomeAsResult
    )
        where TOutcome : IOneOf =>
        new RespondingResultHttpAnswer<TOutcome, IResult>(useCase, outcomeAsResult);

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

    /// <summary>
    /// Answer with a result for each of three outcomes, in their order.
    /// </summary>
    public static IHttpAnswer Responding<TWish, TCase0, TCase1, TCase2, TResult0, TResult1, TResult2>(
        this TakingUseCase<TWish, OneOf<TCase0, TCase1, TCase2>> useCase,
        Func<TCase0, TResult0> firstOutcomeAsResult,
        Func<TCase1, TResult1> secondOutcomeAsResult,
        Func<TCase2, TResult2> thirdOutcomeAsResult
    )
        where TResult0 : IResult
        where TResult1 : IResult
        where TResult2 : IResult =>
        new RespondingResultHttpAnswer<TCase0, TCase1, TCase2, TResult0, TResult1, TResult2>(
            useCase,
            firstOutcomeAsResult,
            secondOutcomeAsResult,
            thirdOutcomeAsResult
        );

    /// <summary>
    /// Answer with a result for each of four outcomes, in their order.
    /// </summary>
    public static IHttpAnswer Responding<TWish, TCase0, TCase1, TCase2, TCase3, TResult0, TResult1, TResult2, TResult3>(
        this TakingUseCase<TWish, OneOf<TCase0, TCase1, TCase2, TCase3>> useCase,
        Func<TCase0, TResult0> firstOutcomeAsResult,
        Func<TCase1, TResult1> secondOutcomeAsResult,
        Func<TCase2, TResult2> thirdOutcomeAsResult,
        Func<TCase3, TResult3> fourthOutcomeAsResult
    )
        where TResult0 : IResult
        where TResult1 : IResult
        where TResult2 : IResult
        where TResult3 : IResult =>
        new RespondingResultHttpAnswer<TCase0, TCase1, TCase2, TCase3, TResult0, TResult1, TResult2, TResult3>(
            useCase,
            firstOutcomeAsResult,
            secondOutcomeAsResult,
            thirdOutcomeAsResult,
            fourthOutcomeAsResult
        );

    /// <summary>
    /// Answer with a result for each of five outcomes, in their order.
    /// </summary>
    public static IHttpAnswer Responding<TWish, TCase0, TCase1, TCase2, TCase3, TCase4, TResult0, TResult1, TResult2, TResult3, TResult4>(
        this TakingUseCase<TWish, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>> useCase,
        Func<TCase0, TResult0> firstOutcomeAsResult,
        Func<TCase1, TResult1> secondOutcomeAsResult,
        Func<TCase2, TResult2> thirdOutcomeAsResult,
        Func<TCase3, TResult3> fourthOutcomeAsResult,
        Func<TCase4, TResult4> fifthOutcomeAsResult
    )
        where TResult0 : IResult
        where TResult1 : IResult
        where TResult2 : IResult
        where TResult3 : IResult
        where TResult4 : IResult =>
        new RespondingResultHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TResult0, TResult1, TResult2, TResult3, TResult4>(
            useCase,
            firstOutcomeAsResult,
            secondOutcomeAsResult,
            thirdOutcomeAsResult,
            fourthOutcomeAsResult,
            fifthOutcomeAsResult
        );

    /// <summary>
    /// Answer with a result for each of six outcomes, in their order.
    /// </summary>
    public static IHttpAnswer Responding<TWish, TCase0, TCase1, TCase2, TCase3, TCase4, TCase5, TResult0, TResult1, TResult2, TResult3, TResult4, TResult5>(
        this TakingUseCase<TWish, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>> useCase,
        Func<TCase0, TResult0> firstOutcomeAsResult,
        Func<TCase1, TResult1> secondOutcomeAsResult,
        Func<TCase2, TResult2> thirdOutcomeAsResult,
        Func<TCase3, TResult3> fourthOutcomeAsResult,
        Func<TCase4, TResult4> fifthOutcomeAsResult,
        Func<TCase5, TResult5> sixthOutcomeAsResult
    )
        where TResult0 : IResult
        where TResult1 : IResult
        where TResult2 : IResult
        where TResult3 : IResult
        where TResult4 : IResult
        where TResult5 : IResult =>
        new RespondingResultHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5, TResult0, TResult1, TResult2, TResult3, TResult4, TResult5>(
            useCase,
            firstOutcomeAsResult,
            secondOutcomeAsResult,
            thirdOutcomeAsResult,
            fourthOutcomeAsResult,
            fifthOutcomeAsResult,
            sixthOutcomeAsResult
        );
}
