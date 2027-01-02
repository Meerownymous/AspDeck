using System.Runtime.CompilerServices;
using AspDeck.Http;
using Eluvion;
using OneOf;
using Replycate;

namespace AspDeck.Eluvion;

public static partial class RespondingSmarts
{
    /// <summary>
    /// Answer to the first of the two outcomes, and the usual one after it.
    /// </summary>
    [OverloadResolutionPriority(2)]
    public static IHttpAnswer Responding<TWish, TCase0, TCase1>(
        this TakingHttpAnswer<TWish, OneOf<TCase0, TCase1>> useCase,
        ICaseAnswer first
    )
        where TCase1 : IRefusal =>
        new RespondingHttpAnswer<TCase0, TCase1>(
            new TakingHttpAnswer<TWish, OneOf<TCase0, TCase1>>.Outcome(useCase),
            new ContentGivingCaseAnswer(first),
            new UsualCaseAnswer()
        );

    /// <summary>
    /// Answer to the first of the three outcomes, and the usual one after it.
    /// </summary>
    [OverloadResolutionPriority(2)]
    public static IHttpAnswer Responding<TWish, TCase0, TCase1, TCase2>(
        this TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2>> useCase,
        ICaseAnswer first
    )
        where TCase1 : IRefusal
        where TCase2 : IRefusal =>
        new RespondingHttpAnswer<TCase0, TCase1, TCase2>(
            new TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2>>.Outcome(useCase),
            new ContentGivingCaseAnswer(first),
            new UsualCaseAnswer(),
            new UsualCaseAnswer()
        );

    /// <summary>
    /// Answers to the first two of the three outcomes, and the usual one after them.
    /// </summary>
    [OverloadResolutionPriority(2)]
    public static IHttpAnswer Responding<TWish, TCase0, TCase1, TCase2>(
        this TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2>> useCase,
        ICaseAnswer first,
        ICaseAnswer second
    )
        where TCase2 : IRefusal =>
        new RespondingHttpAnswer<TCase0, TCase1, TCase2>(
            new TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2>>.Outcome(useCase),
            new ContentGivingCaseAnswer(first),
            new ContentGivingCaseAnswer(second),
            new UsualCaseAnswer()
        );

    /// <summary>
    /// Answer to the first of the four outcomes, and the usual one after it.
    /// </summary>
    [OverloadResolutionPriority(2)]
    public static IHttpAnswer Responding<TWish, TCase0, TCase1, TCase2, TCase3>(
        this TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3>> useCase,
        ICaseAnswer first
    )
        where TCase1 : IRefusal
        where TCase2 : IRefusal
        where TCase3 : IRefusal =>
        new RespondingHttpAnswer<TCase0, TCase1, TCase2, TCase3>(
            new TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3>>.Outcome(useCase),
            new ContentGivingCaseAnswer(first),
            new UsualCaseAnswer(),
            new UsualCaseAnswer(),
            new UsualCaseAnswer()
        );

    /// <summary>
    /// Answers to the first two of the four outcomes, and the usual one after them.
    /// </summary>
    [OverloadResolutionPriority(2)]
    public static IHttpAnswer Responding<TWish, TCase0, TCase1, TCase2, TCase3>(
        this TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3>> useCase,
        ICaseAnswer first,
        ICaseAnswer second
    )
        where TCase2 : IRefusal
        where TCase3 : IRefusal =>
        new RespondingHttpAnswer<TCase0, TCase1, TCase2, TCase3>(
            new TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3>>.Outcome(useCase),
            new ContentGivingCaseAnswer(first),
            new ContentGivingCaseAnswer(second),
            new UsualCaseAnswer(),
            new UsualCaseAnswer()
        );

    /// <summary>
    /// Answers to the first three of the four outcomes, and the usual one after them.
    /// </summary>
    [OverloadResolutionPriority(2)]
    public static IHttpAnswer Responding<TWish, TCase0, TCase1, TCase2, TCase3>(
        this TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3>> useCase,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third
    )
        where TCase3 : IRefusal =>
        new RespondingHttpAnswer<TCase0, TCase1, TCase2, TCase3>(
            new TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3>>.Outcome(useCase),
            new ContentGivingCaseAnswer(first),
            new ContentGivingCaseAnswer(second),
            new ContentGivingCaseAnswer(third),
            new UsualCaseAnswer()
        );

    /// <summary>
    /// Answer to the first of the five outcomes, and the usual one after it.
    /// </summary>
    [OverloadResolutionPriority(2)]
    public static IHttpAnswer Responding<TWish, TCase0, TCase1, TCase2, TCase3, TCase4>(
        this TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>> useCase,
        ICaseAnswer first
    )
        where TCase1 : IRefusal
        where TCase2 : IRefusal
        where TCase3 : IRefusal
        where TCase4 : IRefusal =>
        new RespondingHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4>(
            new TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>>.Outcome(useCase),
            new ContentGivingCaseAnswer(first),
            new UsualCaseAnswer(),
            new UsualCaseAnswer(),
            new UsualCaseAnswer(),
            new UsualCaseAnswer()
        );

    /// <summary>
    /// Answers to the first two of the five outcomes, and the usual one after them.
    /// </summary>
    [OverloadResolutionPriority(2)]
    public static IHttpAnswer Responding<TWish, TCase0, TCase1, TCase2, TCase3, TCase4>(
        this TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>> useCase,
        ICaseAnswer first,
        ICaseAnswer second
    )
        where TCase2 : IRefusal
        where TCase3 : IRefusal
        where TCase4 : IRefusal =>
        new RespondingHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4>(
            new TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>>.Outcome(useCase),
            new ContentGivingCaseAnswer(first),
            new ContentGivingCaseAnswer(second),
            new UsualCaseAnswer(),
            new UsualCaseAnswer(),
            new UsualCaseAnswer()
        );

    /// <summary>
    /// Answers to the first three of the five outcomes, and the usual one after them.
    /// </summary>
    [OverloadResolutionPriority(2)]
    public static IHttpAnswer Responding<TWish, TCase0, TCase1, TCase2, TCase3, TCase4>(
        this TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>> useCase,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third
    )
        where TCase3 : IRefusal
        where TCase4 : IRefusal =>
        new RespondingHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4>(
            new TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>>.Outcome(useCase),
            new ContentGivingCaseAnswer(first),
            new ContentGivingCaseAnswer(second),
            new ContentGivingCaseAnswer(third),
            new UsualCaseAnswer(),
            new UsualCaseAnswer()
        );

    /// <summary>
    /// Answers to the first four of the five outcomes, and the usual one after them.
    /// </summary>
    [OverloadResolutionPriority(2)]
    public static IHttpAnswer Responding<TWish, TCase0, TCase1, TCase2, TCase3, TCase4>(
        this TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>> useCase,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth
    )
        where TCase4 : IRefusal =>
        new RespondingHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4>(
            new TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>>.Outcome(useCase),
            new ContentGivingCaseAnswer(first),
            new ContentGivingCaseAnswer(second),
            new ContentGivingCaseAnswer(third),
            new ContentGivingCaseAnswer(fourth),
            new UsualCaseAnswer()
        );

    /// <summary>
    /// Answer to the first of the six outcomes, and the usual one after it.
    /// </summary>
    [OverloadResolutionPriority(2)]
    public static IHttpAnswer Responding<TWish, TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>(
        this TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>> useCase,
        ICaseAnswer first
    )
        where TCase1 : IRefusal
        where TCase2 : IRefusal
        where TCase3 : IRefusal
        where TCase4 : IRefusal
        where TCase5 : IRefusal =>
        new RespondingHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>(
            new TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>>.Outcome(useCase),
            new ContentGivingCaseAnswer(first),
            new UsualCaseAnswer(),
            new UsualCaseAnswer(),
            new UsualCaseAnswer(),
            new UsualCaseAnswer(),
            new UsualCaseAnswer()
        );

    /// <summary>
    /// Answers to the first two of the six outcomes, and the usual one after them.
    /// </summary>
    [OverloadResolutionPriority(2)]
    public static IHttpAnswer Responding<TWish, TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>(
        this TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>> useCase,
        ICaseAnswer first,
        ICaseAnswer second
    )
        where TCase2 : IRefusal
        where TCase3 : IRefusal
        where TCase4 : IRefusal
        where TCase5 : IRefusal =>
        new RespondingHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>(
            new TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>>.Outcome(useCase),
            new ContentGivingCaseAnswer(first),
            new ContentGivingCaseAnswer(second),
            new UsualCaseAnswer(),
            new UsualCaseAnswer(),
            new UsualCaseAnswer(),
            new UsualCaseAnswer()
        );

    /// <summary>
    /// Answers to the first three of the six outcomes, and the usual one after them.
    /// </summary>
    [OverloadResolutionPriority(2)]
    public static IHttpAnswer Responding<TWish, TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>(
        this TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>> useCase,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third
    )
        where TCase3 : IRefusal
        where TCase4 : IRefusal
        where TCase5 : IRefusal =>
        new RespondingHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>(
            new TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>>.Outcome(useCase),
            new ContentGivingCaseAnswer(first),
            new ContentGivingCaseAnswer(second),
            new ContentGivingCaseAnswer(third),
            new UsualCaseAnswer(),
            new UsualCaseAnswer(),
            new UsualCaseAnswer()
        );

    /// <summary>
    /// Answers to the first four of the six outcomes, and the usual one after them.
    /// </summary>
    [OverloadResolutionPriority(2)]
    public static IHttpAnswer Responding<TWish, TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>(
        this TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>> useCase,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth
    )
        where TCase4 : IRefusal
        where TCase5 : IRefusal =>
        new RespondingHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>(
            new TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>>.Outcome(useCase),
            new ContentGivingCaseAnswer(first),
            new ContentGivingCaseAnswer(second),
            new ContentGivingCaseAnswer(third),
            new ContentGivingCaseAnswer(fourth),
            new UsualCaseAnswer(),
            new UsualCaseAnswer()
        );

    /// <summary>
    /// Answers to the first five of the six outcomes, and the usual one after them.
    /// </summary>
    [OverloadResolutionPriority(2)]
    public static IHttpAnswer Responding<TWish, TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>(
        this TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>> useCase,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth,
        ICaseAnswer fifth
    )
        where TCase5 : IRefusal =>
        new RespondingHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>(
            new TakingHttpAnswer<TWish, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>>.Outcome(useCase),
            new ContentGivingCaseAnswer(first),
            new ContentGivingCaseAnswer(second),
            new ContentGivingCaseAnswer(third),
            new ContentGivingCaseAnswer(fourth),
            new ContentGivingCaseAnswer(fifth),
            new UsualCaseAnswer()
        );
}
