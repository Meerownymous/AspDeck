using System.Runtime.CompilerServices;
using AspDeck.Http;
using Microsoft.AspNetCore.Http;
using OneOf;

namespace AspDeck.Route;

public static partial class RespondingSmarts
{
    /// <summary>
    /// Route whose answer a function makes from the only outcome of a method.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<T0, T1, T2, T3, T4, TOutcome, TResult>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, TOutcome> valuesAsOutcome,
        Func<TOutcome, TResult> outcomeAsResult
    )
        where TResult : IResult =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new RespondingResultHttpAnswer<TOutcome, TResult>(
                new MethodRequestValue<T0, T1, T2, T3, T4, TOutcome>(new TakingRoute<(T0, T1, T2, T3, T4)>.TakenValue(route), valuesAsOutcome),
                outcomeAsResult
            )
        );

    /// <summary>
    /// Refuses a single function if a method has several outcomes.
    /// </summary>
    [Obsolete("The method has several outcomes. Name an answer for each one, in their order.", true)]
    [OverloadResolutionPriority(4)]
    public static IRoute Responding<T0, T1, T2, T3, T4, TOutcome>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, TOutcome> valuesAsOutcome,
        Func<TOutcome, IResult> outcomeAsResult
    )
        where TOutcome : IOneOf =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new MissingHttpAnswer("Its method has several outcomes. Name an answer for each one, in their order.")
        );

    /// <summary>
    /// Refuses a function for just one outcome if a method has several.
    /// </summary>
    [Obsolete("The method has several outcomes. Name an answer for each one, in their order.", true)]
    [OverloadResolutionPriority(3)]
    public static IRoute Responding<T0, T1, T2, T3, T4, TOutcome>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, TOutcome> valuesAsOutcome,
        Func<dynamic, IResult> outcomeAsResult
    )
        where TOutcome : IOneOf =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new MissingHttpAnswer("Its method has several outcomes. Name an answer for each one, in their order.")
        );

    /// <summary>
    /// Route whose answer a function makes from the only outcome of an asynchronous method.
    /// </summary>
    [OverloadResolutionPriority(2)]
    public static IRoute Responding<T0, T1, T2, T3, T4, TOutcome, TResult>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, Task<TOutcome>> valuesAsOutcome,
        Func<TOutcome, TResult> outcomeAsResult
    )
        where TResult : IResult =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new RespondingResultHttpAnswer<TOutcome, TResult>(
                new MethodRequestValue<T0, T1, T2, T3, T4, TOutcome>(new TakingRoute<(T0, T1, T2, T3, T4)>.TakenValue(route), valuesAsOutcome),
                outcomeAsResult
            )
        );

    /// <summary>
    /// Refuses a single function if an asynchronous method has several outcomes.
    /// </summary>
    [Obsolete("The method has several outcomes. Name an answer for each one, in their order.", true)]
    [OverloadResolutionPriority(4)]
    public static IRoute Responding<T0, T1, T2, T3, T4, TOutcome>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, Task<TOutcome>> valuesAsOutcome,
        Func<TOutcome, IResult> outcomeAsResult
    )
        where TOutcome : IOneOf =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new MissingHttpAnswer("Its method has several outcomes. Name an answer for each one, in their order.")
        );

    /// <summary>
    /// Refuses a function for just one outcome if an asynchronous method has several.
    /// </summary>
    [Obsolete("The method has several outcomes. Name an answer for each one, in their order.", true)]
    [OverloadResolutionPriority(3)]
    public static IRoute Responding<T0, T1, T2, T3, T4, TOutcome>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, Task<TOutcome>> valuesAsOutcome,
        Func<dynamic, IResult> outcomeAsResult
    )
        where TOutcome : IOneOf =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new MissingHttpAnswer("Its method has several outcomes. Name an answer for each one, in their order.")
        );

    /// <summary>
    /// Route whose answer a function makes from the only outcome of a method that takes a CancellationToken.
    /// </summary>
    [OverloadResolutionPriority(2)]
    public static IRoute Responding<T0, T1, T2, T3, T4, TOutcome, TResult>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, CancellationToken, Task<TOutcome>> valuesAsOutcome,
        Func<TOutcome, TResult> outcomeAsResult
    )
        where TResult : IResult =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new RespondingResultHttpAnswer<TOutcome, TResult>(
                new MethodRequestValue<T0, T1, T2, T3, T4, TOutcome>(new TakingRoute<(T0, T1, T2, T3, T4)>.TakenValue(route), valuesAsOutcome),
                outcomeAsResult
            )
        );

    /// <summary>
    /// Refuses a single function if a method that takes a CancellationToken has several outcomes.
    /// </summary>
    [Obsolete("The method has several outcomes. Name an answer for each one, in their order.", true)]
    [OverloadResolutionPriority(4)]
    public static IRoute Responding<T0, T1, T2, T3, T4, TOutcome>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, CancellationToken, Task<TOutcome>> valuesAsOutcome,
        Func<TOutcome, IResult> outcomeAsResult
    )
        where TOutcome : IOneOf =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new MissingHttpAnswer("Its method has several outcomes. Name an answer for each one, in their order.")
        );

    /// <summary>
    /// Refuses a function for just one outcome if a method that takes a CancellationToken has several.
    /// </summary>
    [Obsolete("The method has several outcomes. Name an answer for each one, in their order.", true)]
    [OverloadResolutionPriority(3)]
    public static IRoute Responding<T0, T1, T2, T3, T4, TOutcome>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, CancellationToken, Task<TOutcome>> valuesAsOutcome,
        Func<dynamic, IResult> outcomeAsResult
    )
        where TOutcome : IOneOf =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new MissingHttpAnswer("Its method has several outcomes. Name an answer for each one, in their order.")
        );
}
