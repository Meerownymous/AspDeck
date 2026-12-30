using AspDeck.Http;
using Microsoft.AspNetCore.Http;
using OneOf;

namespace AspDeck.Route;

public static partial class RespondingSmarts
{
    /// <summary>
    /// Route with one answer for each of the two outcomes of a method, the first one made by a function.
    /// </summary>
    public static IRoute Responding<T, TCase0, TCase1, TResult>(
        this TakingRoute<T> route,
        Func<T, OneOf<TCase0, TCase1>> valueAsOutcome,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second
    )
        where TResult : IResult =>
        new RespondingRoute<T>(
            route,
            new RespondingMixedHttpAnswer<TCase0, TCase1, TResult>(
                new MethodRequestValue<T, OneOf<TCase0, TCase1>>(new TakingRoute<T>.TakenValue(route), valueAsOutcome),
                firstOutcomeAsResult,
                second
            )
        );

    /// <summary>
    /// Route with one answer for each of the two outcomes of an asynchronous method, the first one made by a function.
    /// </summary>
    public static IRoute Responding<T, TCase0, TCase1, TResult>(
        this TakingRoute<T> route,
        Func<T, Task<OneOf<TCase0, TCase1>>> valueAsOutcome,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second
    )
        where TResult : IResult =>
        new RespondingRoute<T>(
            route,
            new RespondingMixedHttpAnswer<TCase0, TCase1, TResult>(
                new MethodRequestValue<T, OneOf<TCase0, TCase1>>(new TakingRoute<T>.TakenValue(route), valueAsOutcome),
                firstOutcomeAsResult,
                second
            )
        );

    /// <summary>
    /// Route with one answer for each of the two outcomes of a method that takes a CancellationToken, the first one made by
    /// a function.
    /// </summary>
    public static IRoute Responding<T, TCase0, TCase1, TResult>(
        this TakingRoute<T> route,
        Func<T, CancellationToken, Task<OneOf<TCase0, TCase1>>> valueAsOutcome,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second
    )
        where TResult : IResult =>
        new RespondingRoute<T>(
            route,
            new RespondingMixedHttpAnswer<TCase0, TCase1, TResult>(
                new MethodRequestValue<T, OneOf<TCase0, TCase1>>(new TakingRoute<T>.TakenValue(route), valueAsOutcome),
                firstOutcomeAsResult,
                second
            )
        );

    /// <summary>
    /// Route with one answer for each of the three outcomes of a method, the first one made by a function.
    /// </summary>
    public static IRoute Responding<T, TCase0, TCase1, TCase2, TResult>(
        this TakingRoute<T> route,
        Func<T, OneOf<TCase0, TCase1, TCase2>> valueAsOutcome,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third
    )
        where TResult : IResult =>
        new RespondingRoute<T>(
            route,
            new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TResult>(
                new MethodRequestValue<T, OneOf<TCase0, TCase1, TCase2>>(new TakingRoute<T>.TakenValue(route), valueAsOutcome),
                firstOutcomeAsResult,
                second,
                third
            )
        );

    /// <summary>
    /// Route with one answer for each of the three outcomes of an asynchronous method, the first one made by a function.
    /// </summary>
    public static IRoute Responding<T, TCase0, TCase1, TCase2, TResult>(
        this TakingRoute<T> route,
        Func<T, Task<OneOf<TCase0, TCase1, TCase2>>> valueAsOutcome,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third
    )
        where TResult : IResult =>
        new RespondingRoute<T>(
            route,
            new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TResult>(
                new MethodRequestValue<T, OneOf<TCase0, TCase1, TCase2>>(new TakingRoute<T>.TakenValue(route), valueAsOutcome),
                firstOutcomeAsResult,
                second,
                third
            )
        );

    /// <summary>
    /// Route with one answer for each of the three outcomes of a method that takes a CancellationToken, the first one made
    /// by a function.
    /// </summary>
    public static IRoute Responding<T, TCase0, TCase1, TCase2, TResult>(
        this TakingRoute<T> route,
        Func<T, CancellationToken, Task<OneOf<TCase0, TCase1, TCase2>>> valueAsOutcome,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third
    )
        where TResult : IResult =>
        new RespondingRoute<T>(
            route,
            new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TResult>(
                new MethodRequestValue<T, OneOf<TCase0, TCase1, TCase2>>(new TakingRoute<T>.TakenValue(route), valueAsOutcome),
                firstOutcomeAsResult,
                second,
                third
            )
        );

    /// <summary>
    /// Route with one answer for each of the four outcomes of a method, the first one made by a function.
    /// </summary>
    public static IRoute Responding<T, TCase0, TCase1, TCase2, TCase3, TResult>(
        this TakingRoute<T> route,
        Func<T, OneOf<TCase0, TCase1, TCase2, TCase3>> valueAsOutcome,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth
    )
        where TResult : IResult =>
        new RespondingRoute<T>(
            route,
            new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TCase3, TResult>(
                new MethodRequestValue<T, OneOf<TCase0, TCase1, TCase2, TCase3>>(new TakingRoute<T>.TakenValue(route), valueAsOutcome),
                firstOutcomeAsResult,
                second,
                third,
                fourth
            )
        );

    /// <summary>
    /// Route with one answer for each of the four outcomes of an asynchronous method, the first one made by a function.
    /// </summary>
    public static IRoute Responding<T, TCase0, TCase1, TCase2, TCase3, TResult>(
        this TakingRoute<T> route,
        Func<T, Task<OneOf<TCase0, TCase1, TCase2, TCase3>>> valueAsOutcome,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth
    )
        where TResult : IResult =>
        new RespondingRoute<T>(
            route,
            new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TCase3, TResult>(
                new MethodRequestValue<T, OneOf<TCase0, TCase1, TCase2, TCase3>>(new TakingRoute<T>.TakenValue(route), valueAsOutcome),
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
    public static IRoute Responding<T, TCase0, TCase1, TCase2, TCase3, TResult>(
        this TakingRoute<T> route,
        Func<T, CancellationToken, Task<OneOf<TCase0, TCase1, TCase2, TCase3>>> valueAsOutcome,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth
    )
        where TResult : IResult =>
        new RespondingRoute<T>(
            route,
            new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TCase3, TResult>(
                new MethodRequestValue<T, OneOf<TCase0, TCase1, TCase2, TCase3>>(new TakingRoute<T>.TakenValue(route), valueAsOutcome),
                firstOutcomeAsResult,
                second,
                third,
                fourth
            )
        );

    /// <summary>
    /// Route with one answer for each of the five outcomes of a method, the first one made by a function.
    /// </summary>
    public static IRoute Responding<T, TCase0, TCase1, TCase2, TCase3, TCase4, TResult>(
        this TakingRoute<T> route,
        Func<T, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>> valueAsOutcome,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth,
        ICaseAnswer fifth
    )
        where TResult : IResult =>
        new RespondingRoute<T>(
            route,
            new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TResult>(
                new MethodRequestValue<T, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>>(new TakingRoute<T>.TakenValue(route), valueAsOutcome),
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
    public static IRoute Responding<T, TCase0, TCase1, TCase2, TCase3, TCase4, TResult>(
        this TakingRoute<T> route,
        Func<T, Task<OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>>> valueAsOutcome,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth,
        ICaseAnswer fifth
    )
        where TResult : IResult =>
        new RespondingRoute<T>(
            route,
            new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TResult>(
                new MethodRequestValue<T, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>>(new TakingRoute<T>.TakenValue(route), valueAsOutcome),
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
    public static IRoute Responding<T, TCase0, TCase1, TCase2, TCase3, TCase4, TResult>(
        this TakingRoute<T> route,
        Func<T, CancellationToken, Task<OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>>> valueAsOutcome,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth,
        ICaseAnswer fifth
    )
        where TResult : IResult =>
        new RespondingRoute<T>(
            route,
            new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TResult>(
                new MethodRequestValue<T, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>>(new TakingRoute<T>.TakenValue(route), valueAsOutcome),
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
    public static IRoute Responding<T, TCase0, TCase1, TCase2, TCase3, TCase4, TCase5, TResult>(
        this TakingRoute<T> route,
        Func<T, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>> valueAsOutcome,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth,
        ICaseAnswer fifth,
        ICaseAnswer sixth
    )
        where TResult : IResult =>
        new RespondingRoute<T>(
            route,
            new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5, TResult>(
                new MethodRequestValue<T, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>>(new TakingRoute<T>.TakenValue(route), valueAsOutcome),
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
    public static IRoute Responding<T, TCase0, TCase1, TCase2, TCase3, TCase4, TCase5, TResult>(
        this TakingRoute<T> route,
        Func<T, Task<OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>>> valueAsOutcome,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth,
        ICaseAnswer fifth,
        ICaseAnswer sixth
    )
        where TResult : IResult =>
        new RespondingRoute<T>(
            route,
            new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5, TResult>(
                new MethodRequestValue<T, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>>(new TakingRoute<T>.TakenValue(route), valueAsOutcome),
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
    public static IRoute Responding<T, TCase0, TCase1, TCase2, TCase3, TCase4, TCase5, TResult>(
        this TakingRoute<T> route,
        Func<T, CancellationToken, Task<OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>>> valueAsOutcome,
        Func<TCase0, TResult> firstOutcomeAsResult,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth,
        ICaseAnswer fifth,
        ICaseAnswer sixth
    )
        where TResult : IResult =>
        new RespondingRoute<T>(
            route,
            new RespondingMixedHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5, TResult>(
                new MethodRequestValue<T, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>>(new TakingRoute<T>.TakenValue(route), valueAsOutcome),
                firstOutcomeAsResult,
                second,
                third,
                fourth,
                fifth,
                sixth
            )
        );
}
