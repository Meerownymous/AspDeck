using System.Runtime.CompilerServices;
using AspDeck.Http;
using Microsoft.AspNetCore.Http;
using OneOf;

namespace AspDeck.Route;

public static partial class RespondingSmarts
{
    /// <summary>
    /// Route with one answer for each of the two outcomes of a method, the first one made by a function.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<TCase0, TCase1, TResult>(
        this TakingRoute<ValueTuple> route,
        Func<OneOf<TCase0, TCase1>> outcome,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second
    )
        where TResult : IResult =>
        new RespondingRoute<ValueTuple>(
            route,
            new RespondingMixedHttpAnswer<TCase0, TCase1, TResult>(
                new MethodRequestValue<OneOf<TCase0, TCase1>>(outcome),
                firstOutcomeAsResult,
                second
            )
        );

    /// <summary>
    /// Route with one answer for each of the two outcomes of an asynchronous method, the first one made by a function.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<TCase0, TCase1, TResult>(
        this TakingRoute<ValueTuple> route,
        Func<Task<OneOf<TCase0, TCase1>>> outcome,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second
    )
        where TResult : IResult =>
        new RespondingRoute<ValueTuple>(
            route,
            new RespondingMixedHttpAnswer<TCase0, TCase1, TResult>(
                new MethodRequestValue<OneOf<TCase0, TCase1>>(outcome),
                firstOutcomeAsResult,
                second
            )
        );

    /// <summary>
    /// Route with one answer for each of the two outcomes of a method that takes a CancellationToken, the first one made by
    /// a function.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<TCase0, TCase1, TResult>(
        this TakingRoute<ValueTuple> route,
        Func<CancellationToken, Task<OneOf<TCase0, TCase1>>> tokenAsOutcome,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second
    )
        where TResult : IResult =>
        new RespondingRoute<ValueTuple>(
            route,
            new RespondingMixedHttpAnswer<TCase0, TCase1, TResult>(
                new MethodRequestValue<OneOf<TCase0, TCase1>>(tokenAsOutcome),
                firstOutcomeAsResult,
                second
            )
        );

    /// <summary>
    /// Route with one answer for each of the three outcomes of a method, the first one made by a function.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<TCase0, TCase1, TCase2, TResult>(
        this TakingRoute<ValueTuple> route,
        Func<OneOf<TCase0, TCase1, TCase2>> outcome,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third
    )
        where TResult : IResult =>
        new RespondingRoute<ValueTuple>(
            route,
            new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TResult>(
                new MethodRequestValue<OneOf<TCase0, TCase1, TCase2>>(outcome),
                firstOutcomeAsResult,
                second,
                third
            )
        );

    /// <summary>
    /// Route with one answer for each of the three outcomes of an asynchronous method, the first one made by a function.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<TCase0, TCase1, TCase2, TResult>(
        this TakingRoute<ValueTuple> route,
        Func<Task<OneOf<TCase0, TCase1, TCase2>>> outcome,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third
    )
        where TResult : IResult =>
        new RespondingRoute<ValueTuple>(
            route,
            new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TResult>(
                new MethodRequestValue<OneOf<TCase0, TCase1, TCase2>>(outcome),
                firstOutcomeAsResult,
                second,
                third
            )
        );

    /// <summary>
    /// Route with one answer for each of the three outcomes of a method that takes a CancellationToken, the first one made
    /// by a function.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<TCase0, TCase1, TCase2, TResult>(
        this TakingRoute<ValueTuple> route,
        Func<CancellationToken, Task<OneOf<TCase0, TCase1, TCase2>>> tokenAsOutcome,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third
    )
        where TResult : IResult =>
        new RespondingRoute<ValueTuple>(
            route,
            new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TResult>(
                new MethodRequestValue<OneOf<TCase0, TCase1, TCase2>>(tokenAsOutcome),
                firstOutcomeAsResult,
                second,
                third
            )
        );

    /// <summary>
    /// Route with one answer for each of the four outcomes of a method, the first one made by a function.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<TCase0, TCase1, TCase2, TCase3, TResult>(
        this TakingRoute<ValueTuple> route,
        Func<OneOf<TCase0, TCase1, TCase2, TCase3>> outcome,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth
    )
        where TResult : IResult =>
        new RespondingRoute<ValueTuple>(
            route,
            new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TCase3, TResult>(
                new MethodRequestValue<OneOf<TCase0, TCase1, TCase2, TCase3>>(outcome),
                firstOutcomeAsResult,
                second,
                third,
                fourth
            )
        );

    /// <summary>
    /// Route with one answer for each of the four outcomes of an asynchronous method, the first one made by a function.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<TCase0, TCase1, TCase2, TCase3, TResult>(
        this TakingRoute<ValueTuple> route,
        Func<Task<OneOf<TCase0, TCase1, TCase2, TCase3>>> outcome,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth
    )
        where TResult : IResult =>
        new RespondingRoute<ValueTuple>(
            route,
            new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TCase3, TResult>(
                new MethodRequestValue<OneOf<TCase0, TCase1, TCase2, TCase3>>(outcome),
                firstOutcomeAsResult,
                second,
                third,
                fourth
            )
        );

    /// <summary>
    /// Route with one answer for each of the four outcomes of a method that takes a CancellationToken, the first one made by
    /// a function.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<TCase0, TCase1, TCase2, TCase3, TResult>(
        this TakingRoute<ValueTuple> route,
        Func<CancellationToken, Task<OneOf<TCase0, TCase1, TCase2, TCase3>>> tokenAsOutcome,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth
    )
        where TResult : IResult =>
        new RespondingRoute<ValueTuple>(
            route,
            new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TCase3, TResult>(
                new MethodRequestValue<OneOf<TCase0, TCase1, TCase2, TCase3>>(tokenAsOutcome),
                firstOutcomeAsResult,
                second,
                third,
                fourth
            )
        );

    /// <summary>
    /// Route with one answer for each of the five outcomes of a method, the first one made by a function.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<TCase0, TCase1, TCase2, TCase3, TCase4, TResult>(
        this TakingRoute<ValueTuple> route,
        Func<OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>> outcome,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth,
        ICaseAnswer fifth
    )
        where TResult : IResult =>
        new RespondingRoute<ValueTuple>(
            route,
            new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TResult>(
                new MethodRequestValue<OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>>(outcome),
                firstOutcomeAsResult,
                second,
                third,
                fourth,
                fifth
            )
        );

    /// <summary>
    /// Route with one answer for each of the five outcomes of an asynchronous method, the first one made by a function.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<TCase0, TCase1, TCase2, TCase3, TCase4, TResult>(
        this TakingRoute<ValueTuple> route,
        Func<Task<OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>>> outcome,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth,
        ICaseAnswer fifth
    )
        where TResult : IResult =>
        new RespondingRoute<ValueTuple>(
            route,
            new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TResult>(
                new MethodRequestValue<OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>>(outcome),
                firstOutcomeAsResult,
                second,
                third,
                fourth,
                fifth
            )
        );

    /// <summary>
    /// Route with one answer for each of the five outcomes of a method that takes a CancellationToken, the first one made by
    /// a function.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<TCase0, TCase1, TCase2, TCase3, TCase4, TResult>(
        this TakingRoute<ValueTuple> route,
        Func<CancellationToken, Task<OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>>> tokenAsOutcome,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth,
        ICaseAnswer fifth
    )
        where TResult : IResult =>
        new RespondingRoute<ValueTuple>(
            route,
            new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TResult>(
                new MethodRequestValue<OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>>(tokenAsOutcome),
                firstOutcomeAsResult,
                second,
                third,
                fourth,
                fifth
            )
        );

    /// <summary>
    /// Route with one answer for each of the six outcomes of a method, the first one made by a function.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5, TResult>(
        this TakingRoute<ValueTuple> route,
        Func<OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>> outcome,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth,
        ICaseAnswer fifth,
        ICaseAnswer sixth
    )
        where TResult : IResult =>
        new RespondingRoute<ValueTuple>(
            route,
            new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5, TResult>(
                new MethodRequestValue<OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>>(outcome),
                firstOutcomeAsResult,
                second,
                third,
                fourth,
                fifth,
                sixth
            )
        );

    /// <summary>
    /// Route with one answer for each of the six outcomes of an asynchronous method, the first one made by a function.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5, TResult>(
        this TakingRoute<ValueTuple> route,
        Func<Task<OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>>> outcome,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth,
        ICaseAnswer fifth,
        ICaseAnswer sixth
    )
        where TResult : IResult =>
        new RespondingRoute<ValueTuple>(
            route,
            new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5, TResult>(
                new MethodRequestValue<OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>>(outcome),
                firstOutcomeAsResult,
                second,
                third,
                fourth,
                fifth,
                sixth
            )
        );

    /// <summary>
    /// Route with one answer for each of the six outcomes of a method that takes a CancellationToken, the first one made by
    /// a function.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5, TResult>(
        this TakingRoute<ValueTuple> route,
        Func<CancellationToken, Task<OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>>> tokenAsOutcome,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth,
        ICaseAnswer fifth,
        ICaseAnswer sixth
    )
        where TResult : IResult =>
        new RespondingRoute<ValueTuple>(
            route,
            new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5, TResult>(
                new MethodRequestValue<OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>>(tokenAsOutcome),
                firstOutcomeAsResult,
                second,
                third,
                fourth,
                fifth,
                sixth
            )
        );
}
