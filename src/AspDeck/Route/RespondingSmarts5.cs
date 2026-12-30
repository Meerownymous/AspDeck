using System.Runtime.CompilerServices;
using AspDeck.Http;
using OneOf;

namespace AspDeck.Route;

public static partial class RespondingSmarts
{
    /// <summary>
    /// Route that answers with the outcome of a method.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<T0, T1, T2, T3, T4, TOutcome>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, TOutcome> valuesAsOutcome,
        ICaseAnswer answer
    ) =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new RespondingHttpAnswer<TOutcome>(
                new MethodRequestValue<T0, T1, T2, T3, T4, TOutcome>(new TakingRoute<(T0, T1, T2, T3, T4)>.TakenValue(route), valuesAsOutcome),
                answer
            )
        );

    /// <summary>
    /// Refuses a single answer if a method has several outcomes.
    /// </summary>
    [Obsolete("The method has several outcomes. Name an answer for each one, in their order.", true)]
    [OverloadResolutionPriority(2)]
    public static IRoute Responding<T0, T1, T2, T3, T4, TOutcome, TAnswer>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, TOutcome> valuesAsOutcome,
        TAnswer answer
    )
        where TOutcome : IOneOf
        where TAnswer : ICaseAnswer =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new RespondingHttpAnswer<TOutcome>(
                new MethodRequestValue<T0, T1, T2, T3, T4, TOutcome>(new TakingRoute<(T0, T1, T2, T3, T4)>.TakenValue(route), valuesAsOutcome),
                answer
            )
        );

    /// <summary>
    /// Route that answers with the outcome of an asynchronous method.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<T0, T1, T2, T3, T4, TOutcome>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, Task<TOutcome>> valuesAsOutcome,
        ICaseAnswer answer
    ) =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new RespondingHttpAnswer<TOutcome>(
                new MethodRequestValue<T0, T1, T2, T3, T4, TOutcome>(new TakingRoute<(T0, T1, T2, T3, T4)>.TakenValue(route), valuesAsOutcome),
                answer
            )
        );

    /// <summary>
    /// Refuses a single answer if an asynchronous method has several outcomes.
    /// </summary>
    [Obsolete("The method has several outcomes. Name an answer for each one, in their order.", true)]
    [OverloadResolutionPriority(2)]
    public static IRoute Responding<T0, T1, T2, T3, T4, TOutcome, TAnswer>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, Task<TOutcome>> valuesAsOutcome,
        TAnswer answer
    )
        where TOutcome : IOneOf
        where TAnswer : ICaseAnswer =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new RespondingHttpAnswer<TOutcome>(
                new MethodRequestValue<T0, T1, T2, T3, T4, TOutcome>(new TakingRoute<(T0, T1, T2, T3, T4)>.TakenValue(route), valuesAsOutcome),
                answer
            )
        );

    /// <summary>
    /// Route that answers with the outcome of a method that takes a CancellationToken.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<T0, T1, T2, T3, T4, TOutcome>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, CancellationToken, Task<TOutcome>> valuesAsOutcome,
        ICaseAnswer answer
    ) =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new RespondingHttpAnswer<TOutcome>(
                new MethodRequestValue<T0, T1, T2, T3, T4, TOutcome>(new TakingRoute<(T0, T1, T2, T3, T4)>.TakenValue(route), valuesAsOutcome),
                answer
            )
        );

    /// <summary>
    /// Refuses a single answer if a method that takes a CancellationToken has several outcomes.
    /// </summary>
    [Obsolete("The method has several outcomes. Name an answer for each one, in their order.", true)]
    [OverloadResolutionPriority(2)]
    public static IRoute Responding<T0, T1, T2, T3, T4, TOutcome, TAnswer>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, CancellationToken, Task<TOutcome>> valuesAsOutcome,
        TAnswer answer
    )
        where TOutcome : IOneOf
        where TAnswer : ICaseAnswer =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new RespondingHttpAnswer<TOutcome>(
                new MethodRequestValue<T0, T1, T2, T3, T4, TOutcome>(new TakingRoute<(T0, T1, T2, T3, T4)>.TakenValue(route), valuesAsOutcome),
                answer
            )
        );

    /// <summary>
    /// Route with one answer for each of the two outcomes of a method.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<T0, T1, T2, T3, T4, TCase0, TCase1>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, OneOf<TCase0, TCase1>> valuesAsOutcome,
        ICaseAnswer first,
        ICaseAnswer second
    ) =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new RespondingHttpAnswer<TCase0, TCase1>(
                new MethodRequestValue<T0, T1, T2, T3, T4, OneOf<TCase0, TCase1>>(new TakingRoute<(T0, T1, T2, T3, T4)>.TakenValue(route), valuesAsOutcome),
                first,
                second
            )
        );

    /// <summary>
    /// Route with one answer for each of the two outcomes of an asynchronous method.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<T0, T1, T2, T3, T4, TCase0, TCase1>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, Task<OneOf<TCase0, TCase1>>> valuesAsOutcome,
        ICaseAnswer first,
        ICaseAnswer second
    ) =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new RespondingHttpAnswer<TCase0, TCase1>(
                new MethodRequestValue<T0, T1, T2, T3, T4, OneOf<TCase0, TCase1>>(new TakingRoute<(T0, T1, T2, T3, T4)>.TakenValue(route), valuesAsOutcome),
                first,
                second
            )
        );

    /// <summary>
    /// Route with one answer for each of the two outcomes of a method that takes a CancellationToken.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<T0, T1, T2, T3, T4, TCase0, TCase1>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, CancellationToken, Task<OneOf<TCase0, TCase1>>> valuesAsOutcome,
        ICaseAnswer first,
        ICaseAnswer second
    ) =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new RespondingHttpAnswer<TCase0, TCase1>(
                new MethodRequestValue<T0, T1, T2, T3, T4, OneOf<TCase0, TCase1>>(new TakingRoute<(T0, T1, T2, T3, T4)>.TakenValue(route), valuesAsOutcome),
                first,
                second
            )
        );

    /// <summary>
    /// Route with one answer for each of the three outcomes of a method.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<T0, T1, T2, T3, T4, TCase0, TCase1, TCase2>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, OneOf<TCase0, TCase1, TCase2>> valuesAsOutcome,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third
    ) =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new RespondingHttpAnswer<TCase0, TCase1, TCase2>(
                new MethodRequestValue<T0, T1, T2, T3, T4, OneOf<TCase0, TCase1, TCase2>>(new TakingRoute<(T0, T1, T2, T3, T4)>.TakenValue(route), valuesAsOutcome),
                first,
                second,
                third
            )
        );

    /// <summary>
    /// Route with one answer for each of the three outcomes of an asynchronous method.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<T0, T1, T2, T3, T4, TCase0, TCase1, TCase2>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, Task<OneOf<TCase0, TCase1, TCase2>>> valuesAsOutcome,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third
    ) =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new RespondingHttpAnswer<TCase0, TCase1, TCase2>(
                new MethodRequestValue<T0, T1, T2, T3, T4, OneOf<TCase0, TCase1, TCase2>>(new TakingRoute<(T0, T1, T2, T3, T4)>.TakenValue(route), valuesAsOutcome),
                first,
                second,
                third
            )
        );

    /// <summary>
    /// Route with one answer for each of the three outcomes of a method that takes a CancellationToken.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<T0, T1, T2, T3, T4, TCase0, TCase1, TCase2>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, CancellationToken, Task<OneOf<TCase0, TCase1, TCase2>>> valuesAsOutcome,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third
    ) =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new RespondingHttpAnswer<TCase0, TCase1, TCase2>(
                new MethodRequestValue<T0, T1, T2, T3, T4, OneOf<TCase0, TCase1, TCase2>>(new TakingRoute<(T0, T1, T2, T3, T4)>.TakenValue(route), valuesAsOutcome),
                first,
                second,
                third
            )
        );

    /// <summary>
    /// Route with one answer for each of the four outcomes of a method.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<T0, T1, T2, T3, T4, TCase0, TCase1, TCase2, TCase3>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, OneOf<TCase0, TCase1, TCase2, TCase3>> valuesAsOutcome,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth
    ) =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new RespondingHttpAnswer<TCase0, TCase1, TCase2, TCase3>(
                new MethodRequestValue<T0, T1, T2, T3, T4, OneOf<TCase0, TCase1, TCase2, TCase3>>(new TakingRoute<(T0, T1, T2, T3, T4)>.TakenValue(route), valuesAsOutcome),
                first,
                second,
                third,
                fourth
            )
        );

    /// <summary>
    /// Route with one answer for each of the four outcomes of an asynchronous method.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<T0, T1, T2, T3, T4, TCase0, TCase1, TCase2, TCase3>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, Task<OneOf<TCase0, TCase1, TCase2, TCase3>>> valuesAsOutcome,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth
    ) =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new RespondingHttpAnswer<TCase0, TCase1, TCase2, TCase3>(
                new MethodRequestValue<T0, T1, T2, T3, T4, OneOf<TCase0, TCase1, TCase2, TCase3>>(new TakingRoute<(T0, T1, T2, T3, T4)>.TakenValue(route), valuesAsOutcome),
                first,
                second,
                third,
                fourth
            )
        );

    /// <summary>
    /// Route with one answer for each of the four outcomes of a method that takes a CancellationToken.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<T0, T1, T2, T3, T4, TCase0, TCase1, TCase2, TCase3>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, CancellationToken, Task<OneOf<TCase0, TCase1, TCase2, TCase3>>> valuesAsOutcome,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth
    ) =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new RespondingHttpAnswer<TCase0, TCase1, TCase2, TCase3>(
                new MethodRequestValue<T0, T1, T2, T3, T4, OneOf<TCase0, TCase1, TCase2, TCase3>>(new TakingRoute<(T0, T1, T2, T3, T4)>.TakenValue(route), valuesAsOutcome),
                first,
                second,
                third,
                fourth
            )
        );

    /// <summary>
    /// Route with one answer for each of the five outcomes of a method.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<T0, T1, T2, T3, T4, TCase0, TCase1, TCase2, TCase3, TCase4>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>> valuesAsOutcome,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth,
        ICaseAnswer fifth
    ) =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new RespondingHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4>(
                new MethodRequestValue<T0, T1, T2, T3, T4, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>>(new TakingRoute<(T0, T1, T2, T3, T4)>.TakenValue(route), valuesAsOutcome),
                first,
                second,
                third,
                fourth,
                fifth
            )
        );

    /// <summary>
    /// Route with one answer for each of the five outcomes of an asynchronous method.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<T0, T1, T2, T3, T4, TCase0, TCase1, TCase2, TCase3, TCase4>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, Task<OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>>> valuesAsOutcome,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth,
        ICaseAnswer fifth
    ) =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new RespondingHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4>(
                new MethodRequestValue<T0, T1, T2, T3, T4, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>>(new TakingRoute<(T0, T1, T2, T3, T4)>.TakenValue(route), valuesAsOutcome),
                first,
                second,
                third,
                fourth,
                fifth
            )
        );

    /// <summary>
    /// Route with one answer for each of the five outcomes of a method that takes a CancellationToken.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<T0, T1, T2, T3, T4, TCase0, TCase1, TCase2, TCase3, TCase4>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, CancellationToken, Task<OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>>> valuesAsOutcome,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth,
        ICaseAnswer fifth
    ) =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new RespondingHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4>(
                new MethodRequestValue<T0, T1, T2, T3, T4, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>>(new TakingRoute<(T0, T1, T2, T3, T4)>.TakenValue(route), valuesAsOutcome),
                first,
                second,
                third,
                fourth,
                fifth
            )
        );

    /// <summary>
    /// Route with one answer for each of the six outcomes of a method.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<T0, T1, T2, T3, T4, TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>> valuesAsOutcome,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth,
        ICaseAnswer fifth,
        ICaseAnswer sixth
    ) =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new RespondingHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>(
                new MethodRequestValue<T0, T1, T2, T3, T4, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>>(new TakingRoute<(T0, T1, T2, T3, T4)>.TakenValue(route), valuesAsOutcome),
                first,
                second,
                third,
                fourth,
                fifth,
                sixth
            )
        );

    /// <summary>
    /// Route with one answer for each of the six outcomes of an asynchronous method.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<T0, T1, T2, T3, T4, TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, Task<OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>>> valuesAsOutcome,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth,
        ICaseAnswer fifth,
        ICaseAnswer sixth
    ) =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new RespondingHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>(
                new MethodRequestValue<T0, T1, T2, T3, T4, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>>(new TakingRoute<(T0, T1, T2, T3, T4)>.TakenValue(route), valuesAsOutcome),
                first,
                second,
                third,
                fourth,
                fifth,
                sixth
            )
        );

    /// <summary>
    /// Route with one answer for each of the six outcomes of a method that takes a CancellationToken.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<T0, T1, T2, T3, T4, TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, CancellationToken, Task<OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>>> valuesAsOutcome,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth,
        ICaseAnswer fifth,
        ICaseAnswer sixth
    ) =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new RespondingHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>(
                new MethodRequestValue<T0, T1, T2, T3, T4, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>>(new TakingRoute<(T0, T1, T2, T3, T4)>.TakenValue(route), valuesAsOutcome),
                first,
                second,
                third,
                fourth,
                fifth,
                sixth
            )
        );
}
