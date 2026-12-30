using System.Runtime.CompilerServices;
using AspDeck.Http;
using OneOf;

namespace AspDeck.Route;

public static partial class RespondingSmarts
{
    /// <summary>
    /// Route that answers with the outcome of a method.
    /// </summary>
    public static IRoute Responding<T, TOutcome>(
        this TakingRoute<T> route,
        Func<T, TOutcome> valueAsOutcome,
        ICaseAnswer answer
    ) =>
        new RespondingRoute<T>(
            route,
            new RespondingHttpAnswer<TOutcome>(
                new MethodRequestValue<T, TOutcome>(new TakingRoute<T>.TakenValue(route), valueAsOutcome),
                answer
            )
        );

    /// <summary>
    /// Refuses a single answer if a method has several outcomes.
    /// </summary>
    [Obsolete("The method has several outcomes. Name an answer for each one, in their order.", true)]
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<T, TOutcome, TAnswer>(
        this TakingRoute<T> route,
        Func<T, TOutcome> valueAsOutcome,
        TAnswer answer
    )
        where TOutcome : IOneOf
        where TAnswer : ICaseAnswer =>
        new RespondingRoute<T>(
            route,
            new RespondingHttpAnswer<TOutcome>(
                new MethodRequestValue<T, TOutcome>(new TakingRoute<T>.TakenValue(route), valueAsOutcome),
                answer
            )
        );

    /// <summary>
    /// Route that answers with the outcome of an asynchronous method.
    /// </summary>
    public static IRoute Responding<T, TOutcome>(
        this TakingRoute<T> route,
        Func<T, Task<TOutcome>> valueAsOutcome,
        ICaseAnswer answer
    ) =>
        new RespondingRoute<T>(
            route,
            new RespondingHttpAnswer<TOutcome>(
                new MethodRequestValue<T, TOutcome>(new TakingRoute<T>.TakenValue(route), valueAsOutcome),
                answer
            )
        );

    /// <summary>
    /// Refuses a single answer if an asynchronous method has several outcomes.
    /// </summary>
    [Obsolete("The method has several outcomes. Name an answer for each one, in their order.", true)]
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<T, TOutcome, TAnswer>(
        this TakingRoute<T> route,
        Func<T, Task<TOutcome>> valueAsOutcome,
        TAnswer answer
    )
        where TOutcome : IOneOf
        where TAnswer : ICaseAnswer =>
        new RespondingRoute<T>(
            route,
            new RespondingHttpAnswer<TOutcome>(
                new MethodRequestValue<T, TOutcome>(new TakingRoute<T>.TakenValue(route), valueAsOutcome),
                answer
            )
        );

    /// <summary>
    /// Route that answers with the outcome of a method that takes a CancellationToken.
    /// </summary>
    public static IRoute Responding<T, TOutcome>(
        this TakingRoute<T> route,
        Func<T, CancellationToken, Task<TOutcome>> valueAsOutcome,
        ICaseAnswer answer
    ) =>
        new RespondingRoute<T>(
            route,
            new RespondingHttpAnswer<TOutcome>(
                new MethodRequestValue<T, TOutcome>(new TakingRoute<T>.TakenValue(route), valueAsOutcome),
                answer
            )
        );

    /// <summary>
    /// Refuses a single answer if a method that takes a CancellationToken has several outcomes.
    /// </summary>
    [Obsolete("The method has several outcomes. Name an answer for each one, in their order.", true)]
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<T, TOutcome, TAnswer>(
        this TakingRoute<T> route,
        Func<T, CancellationToken, Task<TOutcome>> valueAsOutcome,
        TAnswer answer
    )
        where TOutcome : IOneOf
        where TAnswer : ICaseAnswer =>
        new RespondingRoute<T>(
            route,
            new RespondingHttpAnswer<TOutcome>(
                new MethodRequestValue<T, TOutcome>(new TakingRoute<T>.TakenValue(route), valueAsOutcome),
                answer
            )
        );

    /// <summary>
    /// Route with one answer for each of the two outcomes of a method.
    /// </summary>
    public static IRoute Responding<T, TCase0, TCase1>(
        this TakingRoute<T> route,
        Func<T, OneOf<TCase0, TCase1>> valueAsOutcome,
        ICaseAnswer first,
        ICaseAnswer second
    ) =>
        new RespondingRoute<T>(
            route,
            new RespondingHttpAnswer<TCase0, TCase1>(
                new MethodRequestValue<T, OneOf<TCase0, TCase1>>(new TakingRoute<T>.TakenValue(route), valueAsOutcome),
                first,
                second
            )
        );

    /// <summary>
    /// Route with one answer for each of the two outcomes of an asynchronous method.
    /// </summary>
    public static IRoute Responding<T, TCase0, TCase1>(
        this TakingRoute<T> route,
        Func<T, Task<OneOf<TCase0, TCase1>>> valueAsOutcome,
        ICaseAnswer first,
        ICaseAnswer second
    ) =>
        new RespondingRoute<T>(
            route,
            new RespondingHttpAnswer<TCase0, TCase1>(
                new MethodRequestValue<T, OneOf<TCase0, TCase1>>(new TakingRoute<T>.TakenValue(route), valueAsOutcome),
                first,
                second
            )
        );

    /// <summary>
    /// Route with one answer for each of the two outcomes of a method that takes a CancellationToken.
    /// </summary>
    public static IRoute Responding<T, TCase0, TCase1>(
        this TakingRoute<T> route,
        Func<T, CancellationToken, Task<OneOf<TCase0, TCase1>>> valueAsOutcome,
        ICaseAnswer first,
        ICaseAnswer second
    ) =>
        new RespondingRoute<T>(
            route,
            new RespondingHttpAnswer<TCase0, TCase1>(
                new MethodRequestValue<T, OneOf<TCase0, TCase1>>(new TakingRoute<T>.TakenValue(route), valueAsOutcome),
                first,
                second
            )
        );

    /// <summary>
    /// Route with one answer for each of the three outcomes of a method.
    /// </summary>
    public static IRoute Responding<T, TCase0, TCase1, TCase2>(
        this TakingRoute<T> route,
        Func<T, OneOf<TCase0, TCase1, TCase2>> valueAsOutcome,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third
    ) =>
        new RespondingRoute<T>(
            route,
            new RespondingHttpAnswer<TCase0, TCase1, TCase2>(
                new MethodRequestValue<T, OneOf<TCase0, TCase1, TCase2>>(new TakingRoute<T>.TakenValue(route), valueAsOutcome),
                first,
                second,
                third
            )
        );

    /// <summary>
    /// Route with one answer for each of the three outcomes of an asynchronous method.
    /// </summary>
    public static IRoute Responding<T, TCase0, TCase1, TCase2>(
        this TakingRoute<T> route,
        Func<T, Task<OneOf<TCase0, TCase1, TCase2>>> valueAsOutcome,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third
    ) =>
        new RespondingRoute<T>(
            route,
            new RespondingHttpAnswer<TCase0, TCase1, TCase2>(
                new MethodRequestValue<T, OneOf<TCase0, TCase1, TCase2>>(new TakingRoute<T>.TakenValue(route), valueAsOutcome),
                first,
                second,
                third
            )
        );

    /// <summary>
    /// Route with one answer for each of the three outcomes of a method that takes a CancellationToken.
    /// </summary>
    public static IRoute Responding<T, TCase0, TCase1, TCase2>(
        this TakingRoute<T> route,
        Func<T, CancellationToken, Task<OneOf<TCase0, TCase1, TCase2>>> valueAsOutcome,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third
    ) =>
        new RespondingRoute<T>(
            route,
            new RespondingHttpAnswer<TCase0, TCase1, TCase2>(
                new MethodRequestValue<T, OneOf<TCase0, TCase1, TCase2>>(new TakingRoute<T>.TakenValue(route), valueAsOutcome),
                first,
                second,
                third
            )
        );

    /// <summary>
    /// Route with one answer for each of the four outcomes of a method.
    /// </summary>
    public static IRoute Responding<T, TCase0, TCase1, TCase2, TCase3>(
        this TakingRoute<T> route,
        Func<T, OneOf<TCase0, TCase1, TCase2, TCase3>> valueAsOutcome,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth
    ) =>
        new RespondingRoute<T>(
            route,
            new RespondingHttpAnswer<TCase0, TCase1, TCase2, TCase3>(
                new MethodRequestValue<T, OneOf<TCase0, TCase1, TCase2, TCase3>>(new TakingRoute<T>.TakenValue(route), valueAsOutcome),
                first,
                second,
                third,
                fourth
            )
        );

    /// <summary>
    /// Route with one answer for each of the four outcomes of an asynchronous method.
    /// </summary>
    public static IRoute Responding<T, TCase0, TCase1, TCase2, TCase3>(
        this TakingRoute<T> route,
        Func<T, Task<OneOf<TCase0, TCase1, TCase2, TCase3>>> valueAsOutcome,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth
    ) =>
        new RespondingRoute<T>(
            route,
            new RespondingHttpAnswer<TCase0, TCase1, TCase2, TCase3>(
                new MethodRequestValue<T, OneOf<TCase0, TCase1, TCase2, TCase3>>(new TakingRoute<T>.TakenValue(route), valueAsOutcome),
                first,
                second,
                third,
                fourth
            )
        );

    /// <summary>
    /// Route with one answer for each of the four outcomes of a method that takes a CancellationToken.
    /// </summary>
    public static IRoute Responding<T, TCase0, TCase1, TCase2, TCase3>(
        this TakingRoute<T> route,
        Func<T, CancellationToken, Task<OneOf<TCase0, TCase1, TCase2, TCase3>>> valueAsOutcome,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth
    ) =>
        new RespondingRoute<T>(
            route,
            new RespondingHttpAnswer<TCase0, TCase1, TCase2, TCase3>(
                new MethodRequestValue<T, OneOf<TCase0, TCase1, TCase2, TCase3>>(new TakingRoute<T>.TakenValue(route), valueAsOutcome),
                first,
                second,
                third,
                fourth
            )
        );

    /// <summary>
    /// Route with one answer for each of the five outcomes of a method.
    /// </summary>
    public static IRoute Responding<T, TCase0, TCase1, TCase2, TCase3, TCase4>(
        this TakingRoute<T> route,
        Func<T, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>> valueAsOutcome,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth,
        ICaseAnswer fifth
    ) =>
        new RespondingRoute<T>(
            route,
            new RespondingHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4>(
                new MethodRequestValue<T, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>>(new TakingRoute<T>.TakenValue(route), valueAsOutcome),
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
    public static IRoute Responding<T, TCase0, TCase1, TCase2, TCase3, TCase4>(
        this TakingRoute<T> route,
        Func<T, Task<OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>>> valueAsOutcome,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth,
        ICaseAnswer fifth
    ) =>
        new RespondingRoute<T>(
            route,
            new RespondingHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4>(
                new MethodRequestValue<T, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>>(new TakingRoute<T>.TakenValue(route), valueAsOutcome),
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
    public static IRoute Responding<T, TCase0, TCase1, TCase2, TCase3, TCase4>(
        this TakingRoute<T> route,
        Func<T, CancellationToken, Task<OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>>> valueAsOutcome,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth,
        ICaseAnswer fifth
    ) =>
        new RespondingRoute<T>(
            route,
            new RespondingHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4>(
                new MethodRequestValue<T, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>>(new TakingRoute<T>.TakenValue(route), valueAsOutcome),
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
    public static IRoute Responding<T, TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>(
        this TakingRoute<T> route,
        Func<T, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>> valueAsOutcome,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth,
        ICaseAnswer fifth,
        ICaseAnswer sixth
    ) =>
        new RespondingRoute<T>(
            route,
            new RespondingHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>(
                new MethodRequestValue<T, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>>(new TakingRoute<T>.TakenValue(route), valueAsOutcome),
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
    public static IRoute Responding<T, TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>(
        this TakingRoute<T> route,
        Func<T, Task<OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>>> valueAsOutcome,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth,
        ICaseAnswer fifth,
        ICaseAnswer sixth
    ) =>
        new RespondingRoute<T>(
            route,
            new RespondingHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>(
                new MethodRequestValue<T, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>>(new TakingRoute<T>.TakenValue(route), valueAsOutcome),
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
    public static IRoute Responding<T, TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>(
        this TakingRoute<T> route,
        Func<T, CancellationToken, Task<OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>>> valueAsOutcome,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth,
        ICaseAnswer fifth,
        ICaseAnswer sixth
    ) =>
        new RespondingRoute<T>(
            route,
            new RespondingHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>(
                new MethodRequestValue<T, OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>>(new TakingRoute<T>.TakenValue(route), valueAsOutcome),
                first,
                second,
                third,
                fourth,
                fifth,
                sixth
            )
        );
}
