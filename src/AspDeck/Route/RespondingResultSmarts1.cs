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
    public static IRoute Responding<T, TOutcome, TResult>(
        this TakingRoute<T> route,
        Func<T, TOutcome> valueAsOutcome,
        Func<TOutcome, TResult> outcomeAsResult
    )
        where TResult : IResult =>
        new RespondingRoute<T>(
            route,
            new RespondingResultHttpAnswer<TOutcome, TResult>(
                new MethodRequestValue<T, TOutcome>(new TakingRoute<T>.TakenValue(route), valueAsOutcome),
                outcomeAsResult
            )
        );

    /// <summary>
    /// Refuses a single function if a method has several outcomes.
    /// </summary>
    [Obsolete("The method has several outcomes. Name an answer for each one, in their order.", true)]
    [OverloadResolutionPriority(3)]
    public static IRoute Responding<T, TOutcome>(
        this TakingRoute<T> route,
        Func<T, TOutcome> valueAsOutcome,
        Func<TOutcome, IResult> outcomeAsResult
    )
        where TOutcome : IOneOf =>
        new RespondingRoute<T>(
            route,
            new MissingHttpAnswer("Its method has several outcomes. Name an answer for each one, in their order.")
        );

    /// <summary>
    /// Refuses a function for just one outcome if a method has several.
    /// </summary>
    [Obsolete("The method has several outcomes. Name an answer for each one, in their order.", true)]
    [OverloadResolutionPriority(2)]
    public static IRoute Responding<T, TOutcome>(
        this TakingRoute<T> route,
        Func<T, TOutcome> valueAsOutcome,
        Func<dynamic, IResult> outcomeAsResult
    )
        where TOutcome : IOneOf =>
        new RespondingRoute<T>(
            route,
            new MissingHttpAnswer("Its method has several outcomes. Name an answer for each one, in their order.")
        );

    /// <summary>
    /// Route whose answer a function makes from the only outcome of an asynchronous method.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<T, TOutcome, TResult>(
        this TakingRoute<T> route,
        Func<T, Task<TOutcome>> valueAsOutcome,
        Func<TOutcome, TResult> outcomeAsResult
    )
        where TResult : IResult =>
        new RespondingRoute<T>(
            route,
            new RespondingResultHttpAnswer<TOutcome, TResult>(
                new MethodRequestValue<T, TOutcome>(new TakingRoute<T>.TakenValue(route), valueAsOutcome),
                outcomeAsResult
            )
        );

    /// <summary>
    /// Refuses a single function if an asynchronous method has several outcomes.
    /// </summary>
    [Obsolete("The method has several outcomes. Name an answer for each one, in their order.", true)]
    [OverloadResolutionPriority(3)]
    public static IRoute Responding<T, TOutcome>(
        this TakingRoute<T> route,
        Func<T, Task<TOutcome>> valueAsOutcome,
        Func<TOutcome, IResult> outcomeAsResult
    )
        where TOutcome : IOneOf =>
        new RespondingRoute<T>(
            route,
            new MissingHttpAnswer("Its method has several outcomes. Name an answer for each one, in their order.")
        );

    /// <summary>
    /// Refuses a function for just one outcome if an asynchronous method has several.
    /// </summary>
    [Obsolete("The method has several outcomes. Name an answer for each one, in their order.", true)]
    [OverloadResolutionPriority(2)]
    public static IRoute Responding<T, TOutcome>(
        this TakingRoute<T> route,
        Func<T, Task<TOutcome>> valueAsOutcome,
        Func<dynamic, IResult> outcomeAsResult
    )
        where TOutcome : IOneOf =>
        new RespondingRoute<T>(
            route,
            new MissingHttpAnswer("Its method has several outcomes. Name an answer for each one, in their order.")
        );

    /// <summary>
    /// Route whose answer a function makes from the only outcome of a method that takes a CancellationToken.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<T, TOutcome, TResult>(
        this TakingRoute<T> route,
        Func<T, CancellationToken, Task<TOutcome>> valueAsOutcome,
        Func<TOutcome, TResult> outcomeAsResult
    )
        where TResult : IResult =>
        new RespondingRoute<T>(
            route,
            new RespondingResultHttpAnswer<TOutcome, TResult>(
                new MethodRequestValue<T, TOutcome>(new TakingRoute<T>.TakenValue(route), valueAsOutcome),
                outcomeAsResult
            )
        );

    /// <summary>
    /// Refuses a single function if a method that takes a CancellationToken has several outcomes.
    /// </summary>
    [Obsolete("The method has several outcomes. Name an answer for each one, in their order.", true)]
    [OverloadResolutionPriority(3)]
    public static IRoute Responding<T, TOutcome>(
        this TakingRoute<T> route,
        Func<T, CancellationToken, Task<TOutcome>> valueAsOutcome,
        Func<TOutcome, IResult> outcomeAsResult
    )
        where TOutcome : IOneOf =>
        new RespondingRoute<T>(
            route,
            new MissingHttpAnswer("Its method has several outcomes. Name an answer for each one, in their order.")
        );

    /// <summary>
    /// Refuses a function for just one outcome if a method that takes a CancellationToken has several.
    /// </summary>
    [Obsolete("The method has several outcomes. Name an answer for each one, in their order.", true)]
    [OverloadResolutionPriority(2)]
    public static IRoute Responding<T, TOutcome>(
        this TakingRoute<T> route,
        Func<T, CancellationToken, Task<TOutcome>> valueAsOutcome,
        Func<dynamic, IResult> outcomeAsResult
    )
        where TOutcome : IOneOf =>
        new RespondingRoute<T>(
            route,
            new MissingHttpAnswer("Its method has several outcomes. Name an answer for each one, in their order.")
        );
}
