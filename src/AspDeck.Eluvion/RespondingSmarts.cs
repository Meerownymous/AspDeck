using System.Runtime.CompilerServices;
using AspDeck.Http;
using Microsoft.AspNetCore.Http;
using OneOf;
using Replycate;

namespace AspDeck.Eluvion;

/// <summary>
/// Smarts that answer with the outcome of a use case.
/// </summary>
public static partial class RespondingSmarts
{
    /// <summary>
    /// Answer to the only outcome.
    /// </summary>
    public static IHttpAnswer Responding<TWish, TOutcome>(
        this TakingUseCase<TWish, TOutcome> useCase,
        ICaseAnswer answer
    ) =>
        new RespondingHttpAnswer<TOutcome>(useCase, answer);

    /// <summary>
    /// Refuses a single answer for several outcomes.
    /// </summary>
    [Obsolete("The use case has several outcomes. Name an answer for each one, in their order. Only an IRefusal at the end needs none.", true)]
    [OverloadResolutionPriority(1)]
    public static IHttpAnswer Responding<TWish, TOutcome, TAnswer>(
        this TakingUseCase<TWish, TOutcome> useCase,
        TAnswer answer
    )
        where TOutcome : IOneOf
        where TAnswer : ICaseAnswer =>
        new RespondingHttpAnswer<TOutcome>(useCase, answer);

    /// <summary>
    /// One answer for each of the two outcomes, in the same order.
    /// </summary>
    public static IHttpAnswer Responding<TWish, TCase0, TCase1>(
        this TakingUseCase<TWish, OneOf<TCase0, TCase1>> useCase,
        ICaseAnswer first,
        ICaseAnswer second
    ) =>
        new RespondingHttpAnswer<TCase0, TCase1>(
            useCase,
            new ContentGivingCaseAnswer(first),
            new ContentGivingCaseAnswer(second)
        );

    /// <summary>
    /// One answer for each of the three outcomes, in the same order.
    /// </summary>
    public static IHttpAnswer Responding<TWish, TCase0, TCase1, TCase2>(
        this TakingUseCase<TWish, OneOf<TCase0, TCase1, TCase2>> useCase,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third
    ) =>
        new RespondingHttpAnswer<TCase0, TCase1, TCase2>(
            useCase,
            new ContentGivingCaseAnswer(first),
            new ContentGivingCaseAnswer(second),
            new ContentGivingCaseAnswer(third)
        );

    /// <summary>
    /// One answer for each of the four outcomes, in the same order.
    /// </summary>
    public static IHttpAnswer Responding<TWish, TCase0, TCase1, TCase2, TCase3>(
        this TakingUseCase<TWish, OneOf<TCase0, TCase1, TCase2, TCase3>> useCase,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth
    ) =>
        new RespondingHttpAnswer<TCase0, TCase1, TCase2, TCase3>(
            useCase,
            new ContentGivingCaseAnswer(first),
            new ContentGivingCaseAnswer(second),
            new ContentGivingCaseAnswer(third),
            new ContentGivingCaseAnswer(fourth)
        );

    /// <summary>
    /// One answer for each of the five outcomes, in the same order.
    /// </summary>
    public static IHttpAnswer Responding<TWish, TCase0, TCase1, TCase2, TCase3, TCase4>(
        this TakingUseCase<TWish, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>> useCase,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth,
        ICaseAnswer fifth
    ) =>
        new RespondingHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4>(
            useCase,
            new ContentGivingCaseAnswer(first),
            new ContentGivingCaseAnswer(second),
            new ContentGivingCaseAnswer(third),
            new ContentGivingCaseAnswer(fourth),
            new ContentGivingCaseAnswer(fifth)
        );

    /// <summary>
    /// One answer for each of the six outcomes, in the same order.
    /// </summary>
    public static IHttpAnswer Responding<TWish, TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>(
        this TakingUseCase<TWish, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>> useCase,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth,
        ICaseAnswer fifth,
        ICaseAnswer sixth
    ) =>
        new RespondingHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>(
            useCase,
            new ContentGivingCaseAnswer(first),
            new ContentGivingCaseAnswer(second),
            new ContentGivingCaseAnswer(third),
            new ContentGivingCaseAnswer(fourth),
            new ContentGivingCaseAnswer(fifth),
            new ContentGivingCaseAnswer(sixth)
        );

    /// <summary>
    /// One answer for each of the two outcomes, in the same order, with a function for the first.
    /// </summary>
    public static IHttpAnswer Responding<TWish, TCase0, TCase1, TResult>(
        this TakingUseCase<TWish, OneOf<TCase0, TCase1>> useCase,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second
    )
        where TResult : IResult =>
        new RespondingMixedHttpAnswer<TCase0, TCase1, TResult>(
            useCase,
            firstOutcomeAsResult,
            new ContentGivingCaseAnswer(second)
        );

    /// <summary>
    /// One answer for each of the three outcomes, in the same order, with a function for the first.
    /// </summary>
    public static IHttpAnswer Responding<TWish, TCase0, TCase1, TCase2, TResult>(
        this TakingUseCase<TWish, OneOf<TCase0, TCase1, TCase2>> useCase,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third
    )
        where TResult : IResult =>
        new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TResult>(
            useCase,
            firstOutcomeAsResult,
            new ContentGivingCaseAnswer(second),
            new ContentGivingCaseAnswer(third)
        );

    /// <summary>
    /// One answer for each of the four outcomes, in the same order, with a function for the first.
    /// </summary>
    public static IHttpAnswer Responding<TWish, TCase0, TCase1, TCase2, TCase3, TResult>(
        this TakingUseCase<TWish, OneOf<TCase0, TCase1, TCase2, TCase3>> useCase,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth
    )
        where TResult : IResult =>
        new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TCase3, TResult>(
            useCase,
            firstOutcomeAsResult,
            new ContentGivingCaseAnswer(second),
            new ContentGivingCaseAnswer(third),
            new ContentGivingCaseAnswer(fourth)
        );

    /// <summary>
    /// One answer for each of the five outcomes, in the same order, with a function for the first.
    /// </summary>
    public static IHttpAnswer Responding<TWish, TCase0, TCase1, TCase2, TCase3, TCase4, TResult>(
        this TakingUseCase<TWish, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>> useCase,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth,
        ICaseAnswer fifth
    )
        where TResult : IResult =>
        new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TResult>(
            useCase,
            firstOutcomeAsResult,
            new ContentGivingCaseAnswer(second),
            new ContentGivingCaseAnswer(third),
            new ContentGivingCaseAnswer(fourth),
            new ContentGivingCaseAnswer(fifth)
        );

    /// <summary>
    /// One answer for each of the six outcomes, in the same order, with a function for the first.
    /// </summary>
    public static IHttpAnswer Responding<TWish, TCase0, TCase1, TCase2, TCase3, TCase4, TCase5, TResult>(
        this TakingUseCase<TWish, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>> useCase,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth,
        ICaseAnswer fifth,
        ICaseAnswer sixth
    )
        where TResult : IResult =>
        new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5, TResult>(
            useCase,
            firstOutcomeAsResult,
            new ContentGivingCaseAnswer(second),
            new ContentGivingCaseAnswer(third),
            new ContentGivingCaseAnswer(fourth),
            new ContentGivingCaseAnswer(fifth),
            new ContentGivingCaseAnswer(sixth)
        );

    /// <summary>
    /// Result for the only outcome.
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
    /// One result for each of the two outcomes, in the same order.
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
    /// One result for each of the three outcomes, in the same order.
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
    /// One result for each of the four outcomes, in the same order.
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
    /// One result for each of the five outcomes, in the same order.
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
    /// One result for each of the six outcomes, in the same order.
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
