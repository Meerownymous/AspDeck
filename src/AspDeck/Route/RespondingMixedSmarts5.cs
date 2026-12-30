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
    public static IRoute Responding<T0, T1, T2, T3, T4, TCase0, TCase1, TResult>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, OneOf<TCase0, TCase1>> valuesAsOutcome,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second
    )
        where TResult : IResult =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new RespondingMixedHttpAnswer<TCase0, TCase1, TResult>(
                new MethodRequestValue<T0, T1, T2, T3, T4, OneOf<TCase0, TCase1>>(new TakingRoute<(T0, T1, T2, T3, T4)>.TakenValue(route), valuesAsOutcome),
                firstOutcomeAsResult,
                second
            )
        );

    /// <summary>
    /// Route with one answer for each of the two outcomes of an asynchronous method, the first one made by a function.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<T0, T1, T2, T3, T4, TCase0, TCase1, TResult>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, Task<OneOf<TCase0, TCase1>>> valuesAsOutcome,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second
    )
        where TResult : IResult =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new RespondingMixedHttpAnswer<TCase0, TCase1, TResult>(
                new MethodRequestValue<T0, T1, T2, T3, T4, OneOf<TCase0, TCase1>>(new TakingRoute<(T0, T1, T2, T3, T4)>.TakenValue(route), valuesAsOutcome),
                firstOutcomeAsResult,
                second
            )
        );

    /// <summary>
    /// Route with one answer for each of the two outcomes of a method that takes a CancellationToken, the first one made by
    /// a function.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<T0, T1, T2, T3, T4, TCase0, TCase1, TResult>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, CancellationToken, Task<OneOf<TCase0, TCase1>>> valuesAsOutcome,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second
    )
        where TResult : IResult =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new RespondingMixedHttpAnswer<TCase0, TCase1, TResult>(
                new MethodRequestValue<T0, T1, T2, T3, T4, OneOf<TCase0, TCase1>>(new TakingRoute<(T0, T1, T2, T3, T4)>.TakenValue(route), valuesAsOutcome),
                firstOutcomeAsResult,
                second
            )
        );

    /// <summary>
    /// Route with one answer for each of the three outcomes of a method, the first one made by a function.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<T0, T1, T2, T3, T4, TCase0, TCase1, TCase2, TResult>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, OneOf<TCase0, TCase1, TCase2>> valuesAsOutcome,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third
    )
        where TResult : IResult =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TResult>(
                new MethodRequestValue<T0, T1, T2, T3, T4, OneOf<TCase0, TCase1, TCase2>>(new TakingRoute<(T0, T1, T2, T3, T4)>.TakenValue(route), valuesAsOutcome),
                firstOutcomeAsResult,
                second,
                third
            )
        );

    /// <summary>
    /// Route with one answer for each of the three outcomes of an asynchronous method, the first one made by a function.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<T0, T1, T2, T3, T4, TCase0, TCase1, TCase2, TResult>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, Task<OneOf<TCase0, TCase1, TCase2>>> valuesAsOutcome,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third
    )
        where TResult : IResult =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TResult>(
                new MethodRequestValue<T0, T1, T2, T3, T4, OneOf<TCase0, TCase1, TCase2>>(new TakingRoute<(T0, T1, T2, T3, T4)>.TakenValue(route), valuesAsOutcome),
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
    public static IRoute Responding<T0, T1, T2, T3, T4, TCase0, TCase1, TCase2, TResult>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, CancellationToken, Task<OneOf<TCase0, TCase1, TCase2>>> valuesAsOutcome,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third
    )
        where TResult : IResult =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TResult>(
                new MethodRequestValue<T0, T1, T2, T3, T4, OneOf<TCase0, TCase1, TCase2>>(new TakingRoute<(T0, T1, T2, T3, T4)>.TakenValue(route), valuesAsOutcome),
                firstOutcomeAsResult,
                second,
                third
            )
        );

    /// <summary>
    /// Route with one answer for each of the four outcomes of a method, the first one made by a function.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<T0, T1, T2, T3, T4, TCase0, TCase1, TCase2, TCase3, TResult>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, OneOf<TCase0, TCase1, TCase2, TCase3>> valuesAsOutcome,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth
    )
        where TResult : IResult =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TCase3, TResult>(
                new MethodRequestValue<T0, T1, T2, T3, T4, OneOf<TCase0, TCase1, TCase2, TCase3>>(new TakingRoute<(T0, T1, T2, T3, T4)>.TakenValue(route), valuesAsOutcome),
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
    public static IRoute Responding<T0, T1, T2, T3, T4, TCase0, TCase1, TCase2, TCase3, TResult>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, Task<OneOf<TCase0, TCase1, TCase2, TCase3>>> valuesAsOutcome,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth
    )
        where TResult : IResult =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TCase3, TResult>(
                new MethodRequestValue<T0, T1, T2, T3, T4, OneOf<TCase0, TCase1, TCase2, TCase3>>(new TakingRoute<(T0, T1, T2, T3, T4)>.TakenValue(route), valuesAsOutcome),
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
    public static IRoute Responding<T0, T1, T2, T3, T4, TCase0, TCase1, TCase2, TCase3, TResult>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, CancellationToken, Task<OneOf<TCase0, TCase1, TCase2, TCase3>>> valuesAsOutcome,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth
    )
        where TResult : IResult =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TCase3, TResult>(
                new MethodRequestValue<T0, T1, T2, T3, T4, OneOf<TCase0, TCase1, TCase2, TCase3>>(new TakingRoute<(T0, T1, T2, T3, T4)>.TakenValue(route), valuesAsOutcome),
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
    public static IRoute Responding<T0, T1, T2, T3, T4, TCase0, TCase1, TCase2, TCase3, TCase4, TResult>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>> valuesAsOutcome,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth,
        ICaseAnswer fifth
    )
        where TResult : IResult =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TResult>(
                new MethodRequestValue<T0, T1, T2, T3, T4, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>>(new TakingRoute<(T0, T1, T2, T3, T4)>.TakenValue(route), valuesAsOutcome),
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
    public static IRoute Responding<T0, T1, T2, T3, T4, TCase0, TCase1, TCase2, TCase3, TCase4, TResult>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, Task<OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>>> valuesAsOutcome,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth,
        ICaseAnswer fifth
    )
        where TResult : IResult =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TResult>(
                new MethodRequestValue<T0, T1, T2, T3, T4, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>>(new TakingRoute<(T0, T1, T2, T3, T4)>.TakenValue(route), valuesAsOutcome),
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
    public static IRoute Responding<T0, T1, T2, T3, T4, TCase0, TCase1, TCase2, TCase3, TCase4, TResult>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, CancellationToken, Task<OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>>> valuesAsOutcome,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth,
        ICaseAnswer fifth
    )
        where TResult : IResult =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TResult>(
                new MethodRequestValue<T0, T1, T2, T3, T4, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>>(new TakingRoute<(T0, T1, T2, T3, T4)>.TakenValue(route), valuesAsOutcome),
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
    public static IRoute Responding<T0, T1, T2, T3, T4, TCase0, TCase1, TCase2, TCase3, TCase4, TCase5, TResult>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>> valuesAsOutcome,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth,
        ICaseAnswer fifth,
        ICaseAnswer sixth
    )
        where TResult : IResult =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5, TResult>(
                new MethodRequestValue<T0, T1, T2, T3, T4, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>>(new TakingRoute<(T0, T1, T2, T3, T4)>.TakenValue(route), valuesAsOutcome),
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
    public static IRoute Responding<T0, T1, T2, T3, T4, TCase0, TCase1, TCase2, TCase3, TCase4, TCase5, TResult>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, Task<OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>>> valuesAsOutcome,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth,
        ICaseAnswer fifth,
        ICaseAnswer sixth
    )
        where TResult : IResult =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5, TResult>(
                new MethodRequestValue<T0, T1, T2, T3, T4, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>>(new TakingRoute<(T0, T1, T2, T3, T4)>.TakenValue(route), valuesAsOutcome),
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
    public static IRoute Responding<T0, T1, T2, T3, T4, TCase0, TCase1, TCase2, TCase3, TCase4, TCase5, TResult>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, CancellationToken, Task<OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>>> valuesAsOutcome,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth,
        ICaseAnswer fifth,
        ICaseAnswer sixth
    )
        where TResult : IResult =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5, TResult>(
                new MethodRequestValue<T0, T1, T2, T3, T4, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>>(new TakingRoute<(T0, T1, T2, T3, T4)>.TakenValue(route), valuesAsOutcome),
                firstOutcomeAsResult,
                second,
                third,
                fourth,
                fifth,
                sixth
            )
        );
}
