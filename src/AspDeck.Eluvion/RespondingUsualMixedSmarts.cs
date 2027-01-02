using System.Runtime.CompilerServices;
using AspDeck.Http;
using Eluvion;
using Microsoft.AspNetCore.Http;
using OneOf;
using Replycate;

namespace AspDeck.Eluvion;

public static partial class RespondingSmarts
{
    /// <summary>
    /// Result for the first of the two outcomes, and the usual answer after it.
    /// </summary>
    [OverloadResolutionPriority(2)]
    public static IHttpAnswer Responding<TWish, TCase0, TCase1, TResult>(
        this TakingHttpAnswer<TWish, OneOf<TCase0, TCase1>> useCase,
        Func<TCase0, TResult> firstOutcomeAsResult
    )
        where TCase1 : IRefusal
        where TResult : IResult =>
        new RespondingMixedHttpAnswer<TCase0, TCase1, TResult>(
            new TakingHttpAnswer<TWish, OneOf<TCase0, TCase1>>.Outcome(useCase),
            firstOutcomeAsResult,
            new UsualCaseAnswer()
        );

    /// <summary>
    /// Result for the first of the three outcomes, and the usual answer after it.
    /// </summary>
    [OverloadResolutionPriority(2)]
    public static IHttpAnswer Responding<TWish, TCase0, TCase1, TCase2, TResult>(
        this TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2>> useCase,
        Func<TCase0, TResult> firstOutcomeAsResult
    )
        where TCase1 : IRefusal
        where TCase2 : IRefusal
        where TResult : IResult =>
        new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TResult>(
            new TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2>>.Outcome(useCase),
            firstOutcomeAsResult,
            new UsualCaseAnswer(),
            new UsualCaseAnswer()
        );

    /// <summary>
    /// Answers to the first two of the three outcomes, with a function for the first, and the usual one after them.
    /// </summary>
    [OverloadResolutionPriority(2)]
    public static IHttpAnswer Responding<TWish, TCase0, TCase1, TCase2, TResult>(
        this TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2>> useCase,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second
    )
        where TCase2 : IRefusal
        where TResult : IResult =>
        new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TResult>(
            new TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2>>.Outcome(useCase),
            firstOutcomeAsResult,
            new ContentGivingCaseAnswer(second),
            new UsualCaseAnswer()
        );

    /// <summary>
    /// Result for the first of the four outcomes, and the usual answer after it.
    /// </summary>
    [OverloadResolutionPriority(2)]
    public static IHttpAnswer Responding<TWish, TCase0, TCase1, TCase2, TCase3, TResult>(
        this TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3>> useCase,
        Func<TCase0, TResult> firstOutcomeAsResult
    )
        where TCase1 : IRefusal
        where TCase2 : IRefusal
        where TCase3 : IRefusal
        where TResult : IResult =>
        new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TCase3, TResult>(
            new TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3>>.Outcome(useCase),
            firstOutcomeAsResult,
            new UsualCaseAnswer(),
            new UsualCaseAnswer(),
            new UsualCaseAnswer()
        );

    /// <summary>
    /// Answers to the first two of the four outcomes, with a function for the first, and the usual one after them.
    /// </summary>
    [OverloadResolutionPriority(2)]
    public static IHttpAnswer Responding<TWish, TCase0, TCase1, TCase2, TCase3, TResult>(
        this TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3>> useCase,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second
    )
        where TCase2 : IRefusal
        where TCase3 : IRefusal
        where TResult : IResult =>
        new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TCase3, TResult>(
            new TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3>>.Outcome(useCase),
            firstOutcomeAsResult,
            new ContentGivingCaseAnswer(second),
            new UsualCaseAnswer(),
            new UsualCaseAnswer()
        );

    /// <summary>
    /// Answers to the first three of the four outcomes, with a function for the first, and the usual one after them.
    /// </summary>
    [OverloadResolutionPriority(2)]
    public static IHttpAnswer Responding<TWish, TCase0, TCase1, TCase2, TCase3, TResult>(
        this TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3>> useCase,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third
    )
        where TCase3 : IRefusal
        where TResult : IResult =>
        new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TCase3, TResult>(
            new TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3>>.Outcome(useCase),
            firstOutcomeAsResult,
            new ContentGivingCaseAnswer(second),
            new ContentGivingCaseAnswer(third),
            new UsualCaseAnswer()
        );

    /// <summary>
    /// Result for the first of the five outcomes, and the usual answer after it.
    /// </summary>
    [OverloadResolutionPriority(2)]
    public static IHttpAnswer Responding<TWish, TCase0, TCase1, TCase2, TCase3, TCase4, TResult>(
        this TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>> useCase,
        Func<TCase0, TResult> firstOutcomeAsResult
    )
        where TCase1 : IRefusal
        where TCase2 : IRefusal
        where TCase3 : IRefusal
        where TCase4 : IRefusal
        where TResult : IResult =>
        new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TResult>(
            new TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>>.Outcome(useCase),
            firstOutcomeAsResult,
            new UsualCaseAnswer(),
            new UsualCaseAnswer(),
            new UsualCaseAnswer(),
            new UsualCaseAnswer()
        );

    /// <summary>
    /// Answers to the first two of the five outcomes, with a function for the first, and the usual one after them.
    /// </summary>
    [OverloadResolutionPriority(2)]
    public static IHttpAnswer Responding<TWish, TCase0, TCase1, TCase2, TCase3, TCase4, TResult>(
        this TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>> useCase,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second
    )
        where TCase2 : IRefusal
        where TCase3 : IRefusal
        where TCase4 : IRefusal
        where TResult : IResult =>
        new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TResult>(
            new TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>>.Outcome(useCase),
            firstOutcomeAsResult,
            new ContentGivingCaseAnswer(second),
            new UsualCaseAnswer(),
            new UsualCaseAnswer(),
            new UsualCaseAnswer()
        );

    /// <summary>
    /// Answers to the first three of the five outcomes, with a function for the first, and the usual one after them.
    /// </summary>
    [OverloadResolutionPriority(2)]
    public static IHttpAnswer Responding<TWish, TCase0, TCase1, TCase2, TCase3, TCase4, TResult>(
        this TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>> useCase,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third
    )
        where TCase3 : IRefusal
        where TCase4 : IRefusal
        where TResult : IResult =>
        new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TResult>(
            new TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>>.Outcome(useCase),
            firstOutcomeAsResult,
            new ContentGivingCaseAnswer(second),
            new ContentGivingCaseAnswer(third),
            new UsualCaseAnswer(),
            new UsualCaseAnswer()
        );

    /// <summary>
    /// Answers to the first four of the five outcomes, with a function for the first, and the usual one after them.
    /// </summary>
    [OverloadResolutionPriority(2)]
    public static IHttpAnswer Responding<TWish, TCase0, TCase1, TCase2, TCase3, TCase4, TResult>(
        this TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>> useCase,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth
    )
        where TCase4 : IRefusal
        where TResult : IResult =>
        new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TResult>(
            new TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>>.Outcome(useCase),
            firstOutcomeAsResult,
            new ContentGivingCaseAnswer(second),
            new ContentGivingCaseAnswer(third),
            new ContentGivingCaseAnswer(fourth),
            new UsualCaseAnswer()
        );

    /// <summary>
    /// Result for the first of the six outcomes, and the usual answer after it.
    /// </summary>
    [OverloadResolutionPriority(2)]
    public static IHttpAnswer Responding<TWish, TCase0, TCase1, TCase2, TCase3, TCase4, TCase5, TResult>(
        this TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>> useCase,
        Func<TCase0, TResult> firstOutcomeAsResult
    )
        where TCase1 : IRefusal
        where TCase2 : IRefusal
        where TCase3 : IRefusal
        where TCase4 : IRefusal
        where TCase5 : IRefusal
        where TResult : IResult =>
        new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5, TResult>(
            new TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>>.Outcome(useCase),
            firstOutcomeAsResult,
            new UsualCaseAnswer(),
            new UsualCaseAnswer(),
            new UsualCaseAnswer(),
            new UsualCaseAnswer(),
            new UsualCaseAnswer()
        );

    /// <summary>
    /// Answers to the first two of the six outcomes, with a function for the first, and the usual one after them.
    /// </summary>
    [OverloadResolutionPriority(2)]
    public static IHttpAnswer Responding<TWish, TCase0, TCase1, TCase2, TCase3, TCase4, TCase5, TResult>(
        this TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>> useCase,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second
    )
        where TCase2 : IRefusal
        where TCase3 : IRefusal
        where TCase4 : IRefusal
        where TCase5 : IRefusal
        where TResult : IResult =>
        new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5, TResult>(
            new TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>>.Outcome(useCase),
            firstOutcomeAsResult,
            new ContentGivingCaseAnswer(second),
            new UsualCaseAnswer(),
            new UsualCaseAnswer(),
            new UsualCaseAnswer(),
            new UsualCaseAnswer()
        );

    /// <summary>
    /// Answers to the first three of the six outcomes, with a function for the first, and the usual one after them.
    /// </summary>
    [OverloadResolutionPriority(2)]
    public static IHttpAnswer Responding<TWish, TCase0, TCase1, TCase2, TCase3, TCase4, TCase5, TResult>(
        this TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>> useCase,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third
    )
        where TCase3 : IRefusal
        where TCase4 : IRefusal
        where TCase5 : IRefusal
        where TResult : IResult =>
        new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5, TResult>(
            new TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>>.Outcome(useCase),
            firstOutcomeAsResult,
            new ContentGivingCaseAnswer(second),
            new ContentGivingCaseAnswer(third),
            new UsualCaseAnswer(),
            new UsualCaseAnswer(),
            new UsualCaseAnswer()
        );

    /// <summary>
    /// Answers to the first four of the six outcomes, with a function for the first, and the usual one after them.
    /// </summary>
    [OverloadResolutionPriority(2)]
    public static IHttpAnswer Responding<TWish, TCase0, TCase1, TCase2, TCase3, TCase4, TCase5, TResult>(
        this TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>> useCase,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth
    )
        where TCase4 : IRefusal
        where TCase5 : IRefusal
        where TResult : IResult =>
        new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5, TResult>(
            new TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>>.Outcome(useCase),
            firstOutcomeAsResult,
            new ContentGivingCaseAnswer(second),
            new ContentGivingCaseAnswer(third),
            new ContentGivingCaseAnswer(fourth),
            new UsualCaseAnswer(),
            new UsualCaseAnswer()
        );

    /// <summary>
    /// Answers to the first five of the six outcomes, with a function for the first, and the usual one after them.
    /// </summary>
    [OverloadResolutionPriority(2)]
    public static IHttpAnswer Responding<TWish, TCase0, TCase1, TCase2, TCase3, TCase4, TCase5, TResult>(
        this TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>> useCase,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth,
        ICaseAnswer fifth
    )
        where TCase5 : IRefusal
        where TResult : IResult =>
        new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5, TResult>(
            new TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>>.Outcome(useCase),
            firstOutcomeAsResult,
            new ContentGivingCaseAnswer(second),
            new ContentGivingCaseAnswer(third),
            new ContentGivingCaseAnswer(fourth),
            new ContentGivingCaseAnswer(fifth),
            new UsualCaseAnswer()
        );
}
