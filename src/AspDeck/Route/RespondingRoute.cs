using System.Runtime.CompilerServices;
using AspDeck.Http;
using OneOf;

namespace AspDeck.Route;

/// <summary>
/// The given route with the answer added.
/// </summary>
public sealed class RespondingRoute<T>(TakingRoute<T> route, IHttpAnswer answer) : RouteEnvelope(
    new TakingRoute<T>(route, answer)
);

/// <summary>
/// Smarts that let a method answer a route.
/// </summary>
public static partial class RespondingSmarts
{
    /// <summary>
    /// Route that answers with the outcome of a method.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<TOutcome>(
        this TakingRoute<ValueTuple> route,
        Func<TOutcome> outcome,
        ICaseAnswer answer
    ) =>
        new RespondingRoute<ValueTuple>(
            route,
            new RespondingHttpAnswer<TOutcome>(
                new MethodRequestValue<TOutcome>(outcome),
                answer
            )
        );

    /// <summary>
    /// Refuses a single answer if a method has several outcomes.
    /// </summary>
    [Obsolete("The method has several outcomes. Name an answer for each one, in their order.", true)]
    [OverloadResolutionPriority(2)]
    public static IRoute Responding<TOutcome, TAnswer>(
        this TakingRoute<ValueTuple> route,
        Func<TOutcome> outcome,
        TAnswer answer
    )
        where TOutcome : IOneOf
        where TAnswer : ICaseAnswer =>
        new RespondingRoute<ValueTuple>(
            route,
            new RespondingHttpAnswer<TOutcome>(
                new MethodRequestValue<TOutcome>(outcome),
                answer
            )
        );

    /// <summary>
    /// Route that answers with the outcome of an asynchronous method.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<TOutcome>(
        this TakingRoute<ValueTuple> route,
        Func<Task<TOutcome>> outcome,
        ICaseAnswer answer
    ) =>
        new RespondingRoute<ValueTuple>(
            route,
            new RespondingHttpAnswer<TOutcome>(
                new MethodRequestValue<TOutcome>(outcome),
                answer
            )
        );

    /// <summary>
    /// Refuses a single answer if an asynchronous method has several outcomes.
    /// </summary>
    [Obsolete("The method has several outcomes. Name an answer for each one, in their order.", true)]
    [OverloadResolutionPriority(2)]
    public static IRoute Responding<TOutcome, TAnswer>(
        this TakingRoute<ValueTuple> route,
        Func<Task<TOutcome>> outcome,
        TAnswer answer
    )
        where TOutcome : IOneOf
        where TAnswer : ICaseAnswer =>
        new RespondingRoute<ValueTuple>(
            route,
            new RespondingHttpAnswer<TOutcome>(
                new MethodRequestValue<TOutcome>(outcome),
                answer
            )
        );

    /// <summary>
    /// Route that answers with the outcome of a method that takes a CancellationToken.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<TOutcome>(
        this TakingRoute<ValueTuple> route,
        Func<CancellationToken, Task<TOutcome>> tokenAsOutcome,
        ICaseAnswer answer
    ) =>
        new RespondingRoute<ValueTuple>(
            route,
            new RespondingHttpAnswer<TOutcome>(
                new MethodRequestValue<TOutcome>(tokenAsOutcome),
                answer
            )
        );

    /// <summary>
    /// Refuses a single answer if a method that takes a CancellationToken has several outcomes.
    /// </summary>
    [Obsolete("The method has several outcomes. Name an answer for each one, in their order.", true)]
    [OverloadResolutionPriority(2)]
    public static IRoute Responding<TOutcome, TAnswer>(
        this TakingRoute<ValueTuple> route,
        Func<CancellationToken, Task<TOutcome>> tokenAsOutcome,
        TAnswer answer
    )
        where TOutcome : IOneOf
        where TAnswer : ICaseAnswer =>
        new RespondingRoute<ValueTuple>(
            route,
            new RespondingHttpAnswer<TOutcome>(
                new MethodRequestValue<TOutcome>(tokenAsOutcome),
                answer
            )
        );

    /// <summary>
    /// Route with one answer for each of the two outcomes of a method.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<TCase0, TCase1>(
        this TakingRoute<ValueTuple> route,
        Func<OneOf<TCase0, TCase1>> outcome,
        ICaseAnswer first,
        ICaseAnswer second
    ) =>
        new RespondingRoute<ValueTuple>(
            route,
            new RespondingHttpAnswer<TCase0, TCase1>(
                new MethodRequestValue<OneOf<TCase0, TCase1>>(outcome),
                first,
                second
            )
        );

    /// <summary>
    /// Route with one answer for each of the two outcomes of an asynchronous method.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<TCase0, TCase1>(
        this TakingRoute<ValueTuple> route,
        Func<Task<OneOf<TCase0, TCase1>>> outcome,
        ICaseAnswer first,
        ICaseAnswer second
    ) =>
        new RespondingRoute<ValueTuple>(
            route,
            new RespondingHttpAnswer<TCase0, TCase1>(
                new MethodRequestValue<OneOf<TCase0, TCase1>>(outcome),
                first,
                second
            )
        );

    /// <summary>
    /// Route with one answer for each of the two outcomes of a method that takes a CancellationToken.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<TCase0, TCase1>(
        this TakingRoute<ValueTuple> route,
        Func<CancellationToken, Task<OneOf<TCase0, TCase1>>> tokenAsOutcome,
        ICaseAnswer first,
        ICaseAnswer second
    ) =>
        new RespondingRoute<ValueTuple>(
            route,
            new RespondingHttpAnswer<TCase0, TCase1>(
                new MethodRequestValue<OneOf<TCase0, TCase1>>(tokenAsOutcome),
                first,
                second
            )
        );

    /// <summary>
    /// Route with one answer for each of the three outcomes of a method.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<TCase0, TCase1, TCase2>(
        this TakingRoute<ValueTuple> route,
        Func<OneOf<TCase0, TCase1, TCase2>> outcome,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third
    ) =>
        new RespondingRoute<ValueTuple>(
            route,
            new RespondingHttpAnswer<TCase0, TCase1, TCase2>(
                new MethodRequestValue<OneOf<TCase0, TCase1, TCase2>>(outcome),
                first,
                second,
                third
            )
        );

    /// <summary>
    /// Route with one answer for each of the three outcomes of an asynchronous method.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<TCase0, TCase1, TCase2>(
        this TakingRoute<ValueTuple> route,
        Func<Task<OneOf<TCase0, TCase1, TCase2>>> outcome,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third
    ) =>
        new RespondingRoute<ValueTuple>(
            route,
            new RespondingHttpAnswer<TCase0, TCase1, TCase2>(
                new MethodRequestValue<OneOf<TCase0, TCase1, TCase2>>(outcome),
                first,
                second,
                third
            )
        );

    /// <summary>
    /// Route with one answer for each of the three outcomes of a method that takes a CancellationToken.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<TCase0, TCase1, TCase2>(
        this TakingRoute<ValueTuple> route,
        Func<CancellationToken, Task<OneOf<TCase0, TCase1, TCase2>>> tokenAsOutcome,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third
    ) =>
        new RespondingRoute<ValueTuple>(
            route,
            new RespondingHttpAnswer<TCase0, TCase1, TCase2>(
                new MethodRequestValue<OneOf<TCase0, TCase1, TCase2>>(tokenAsOutcome),
                first,
                second,
                third
            )
        );

    /// <summary>
    /// Route with one answer for each of the four outcomes of a method.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<TCase0, TCase1, TCase2, TCase3>(
        this TakingRoute<ValueTuple> route,
        Func<OneOf<TCase0, TCase1, TCase2, TCase3>> outcome,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth
    ) =>
        new RespondingRoute<ValueTuple>(
            route,
            new RespondingHttpAnswer<TCase0, TCase1, TCase2, TCase3>(
                new MethodRequestValue<OneOf<TCase0, TCase1, TCase2, TCase3>>(outcome),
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
    public static IRoute Responding<TCase0, TCase1, TCase2, TCase3>(
        this TakingRoute<ValueTuple> route,
        Func<Task<OneOf<TCase0, TCase1, TCase2, TCase3>>> outcome,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth
    ) =>
        new RespondingRoute<ValueTuple>(
            route,
            new RespondingHttpAnswer<TCase0, TCase1, TCase2, TCase3>(
                new MethodRequestValue<OneOf<TCase0, TCase1, TCase2, TCase3>>(outcome),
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
    public static IRoute Responding<TCase0, TCase1, TCase2, TCase3>(
        this TakingRoute<ValueTuple> route,
        Func<CancellationToken, Task<OneOf<TCase0, TCase1, TCase2, TCase3>>> tokenAsOutcome,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth
    ) =>
        new RespondingRoute<ValueTuple>(
            route,
            new RespondingHttpAnswer<TCase0, TCase1, TCase2, TCase3>(
                new MethodRequestValue<OneOf<TCase0, TCase1, TCase2, TCase3>>(tokenAsOutcome),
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
    public static IRoute Responding<TCase0, TCase1, TCase2, TCase3, TCase4>(
        this TakingRoute<ValueTuple> route,
        Func<OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>> outcome,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth,
        ICaseAnswer fifth
    ) =>
        new RespondingRoute<ValueTuple>(
            route,
            new RespondingHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4>(
                new MethodRequestValue<OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>>(outcome),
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
    public static IRoute Responding<TCase0, TCase1, TCase2, TCase3, TCase4>(
        this TakingRoute<ValueTuple> route,
        Func<Task<OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>>> outcome,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth,
        ICaseAnswer fifth
    ) =>
        new RespondingRoute<ValueTuple>(
            route,
            new RespondingHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4>(
                new MethodRequestValue<OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>>(outcome),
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
    public static IRoute Responding<TCase0, TCase1, TCase2, TCase3, TCase4>(
        this TakingRoute<ValueTuple> route,
        Func<CancellationToken, Task<OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>>> tokenAsOutcome,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth,
        ICaseAnswer fifth
    ) =>
        new RespondingRoute<ValueTuple>(
            route,
            new RespondingHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4>(
                new MethodRequestValue<OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>>(tokenAsOutcome),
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
    public static IRoute Responding<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>(
        this TakingRoute<ValueTuple> route,
        Func<OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>> outcome,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth,
        ICaseAnswer fifth,
        ICaseAnswer sixth
    ) =>
        new RespondingRoute<ValueTuple>(
            route,
            new RespondingHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>(
                new MethodRequestValue<OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>>(outcome),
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
    public static IRoute Responding<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>(
        this TakingRoute<ValueTuple> route,
        Func<Task<OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>>> outcome,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth,
        ICaseAnswer fifth,
        ICaseAnswer sixth
    ) =>
        new RespondingRoute<ValueTuple>(
            route,
            new RespondingHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>(
                new MethodRequestValue<OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>>(outcome),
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
    public static IRoute Responding<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>(
        this TakingRoute<ValueTuple> route,
        Func<CancellationToken, Task<OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>>> tokenAsOutcome,
        ICaseAnswer first,
        ICaseAnswer second,
        ICaseAnswer third,
        ICaseAnswer fourth,
        ICaseAnswer fifth,
        ICaseAnswer sixth
    ) =>
        new RespondingRoute<ValueTuple>(
            route,
            new RespondingHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>(
                new MethodRequestValue<OneOf<TCase0, TCase1, TCase2, TCase3, TCase4, TCase5>>(tokenAsOutcome),
                first,
                second,
                third,
                fourth,
                fifth,
                sixth
            )
        );
}
