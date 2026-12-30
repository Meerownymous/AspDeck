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
    public static IRoute Responding<TOutcome, TResult>(
        this TakingRoute<ValueTuple> route,
        Func<TOutcome> outcome,
        Func<TOutcome, TResult> outcomeAsResult
    )
        where TResult : IResult =>
        new RespondingRoute<ValueTuple>(
            route,
            new RespondingResultHttpAnswer<TOutcome, TResult>(
                new MethodRequestValue<TOutcome>(outcome),
                outcomeAsResult
            )
        );

    /// <summary>
    /// Refuses a single function if a method has several outcomes.
    /// </summary>
    [Obsolete("The method has several outcomes. Name an answer for each one, in their order.", true)]
    [OverloadResolutionPriority(4)]
    public static IRoute Responding<TOutcome>(
        this TakingRoute<ValueTuple> route,
        Func<TOutcome> outcome,
        Func<TOutcome, IResult> outcomeAsResult
    )
        where TOutcome : IOneOf =>
        new RespondingRoute<ValueTuple>(
            route,
            new MissingHttpAnswer("Its method has several outcomes. Name an answer for each one, in their order.")
        );

    /// <summary>
    /// Refuses a function for just one outcome if a method has several.
    /// </summary>
    [Obsolete("The method has several outcomes. Name an answer for each one, in their order.", true)]
    [OverloadResolutionPriority(3)]
    public static IRoute Responding<TOutcome>(
        this TakingRoute<ValueTuple> route,
        Func<TOutcome> outcome,
        Func<dynamic, IResult> outcomeAsResult
    )
        where TOutcome : IOneOf =>
        new RespondingRoute<ValueTuple>(
            route,
            new MissingHttpAnswer("Its method has several outcomes. Name an answer for each one, in their order.")
        );

    /// <summary>
    /// Route whose answer a function makes from the only outcome of an asynchronous method.
    /// </summary>
    [OverloadResolutionPriority(2)]
    public static IRoute Responding<TOutcome, TResult>(
        this TakingRoute<ValueTuple> route,
        Func<Task<TOutcome>> outcome,
        Func<TOutcome, TResult> outcomeAsResult
    )
        where TResult : IResult =>
        new RespondingRoute<ValueTuple>(
            route,
            new RespondingResultHttpAnswer<TOutcome, TResult>(
                new MethodRequestValue<TOutcome>(outcome),
                outcomeAsResult
            )
        );

    /// <summary>
    /// Refuses a single function if an asynchronous method has several outcomes.
    /// </summary>
    [Obsolete("The method has several outcomes. Name an answer for each one, in their order.", true)]
    [OverloadResolutionPriority(4)]
    public static IRoute Responding<TOutcome>(
        this TakingRoute<ValueTuple> route,
        Func<Task<TOutcome>> outcome,
        Func<TOutcome, IResult> outcomeAsResult
    )
        where TOutcome : IOneOf =>
        new RespondingRoute<ValueTuple>(
            route,
            new MissingHttpAnswer("Its method has several outcomes. Name an answer for each one, in their order.")
        );

    /// <summary>
    /// Refuses a function for just one outcome if an asynchronous method has several.
    /// </summary>
    [Obsolete("The method has several outcomes. Name an answer for each one, in their order.", true)]
    [OverloadResolutionPriority(3)]
    public static IRoute Responding<TOutcome>(
        this TakingRoute<ValueTuple> route,
        Func<Task<TOutcome>> outcome,
        Func<dynamic, IResult> outcomeAsResult
    )
        where TOutcome : IOneOf =>
        new RespondingRoute<ValueTuple>(
            route,
            new MissingHttpAnswer("Its method has several outcomes. Name an answer for each one, in their order.")
        );

    /// <summary>
    /// Route whose answer a function makes from the only outcome of a method that takes a CancellationToken.
    /// </summary>
    [OverloadResolutionPriority(2)]
    public static IRoute Responding<TOutcome, TResult>(
        this TakingRoute<ValueTuple> route,
        Func<CancellationToken, Task<TOutcome>> tokenAsOutcome,
        Func<TOutcome, TResult> outcomeAsResult
    )
        where TResult : IResult =>
        new RespondingRoute<ValueTuple>(
            route,
            new RespondingResultHttpAnswer<TOutcome, TResult>(
                new MethodRequestValue<TOutcome>(tokenAsOutcome),
                outcomeAsResult
            )
        );

    /// <summary>
    /// Refuses a single function if a method that takes a CancellationToken has several outcomes.
    /// </summary>
    [Obsolete("The method has several outcomes. Name an answer for each one, in their order.", true)]
    [OverloadResolutionPriority(4)]
    public static IRoute Responding<TOutcome>(
        this TakingRoute<ValueTuple> route,
        Func<CancellationToken, Task<TOutcome>> tokenAsOutcome,
        Func<TOutcome, IResult> outcomeAsResult
    )
        where TOutcome : IOneOf =>
        new RespondingRoute<ValueTuple>(
            route,
            new MissingHttpAnswer("Its method has several outcomes. Name an answer for each one, in their order.")
        );

    /// <summary>
    /// Refuses a function for just one outcome if a method that takes a CancellationToken has several.
    /// </summary>
    [Obsolete("The method has several outcomes. Name an answer for each one, in their order.", true)]
    [OverloadResolutionPriority(3)]
    public static IRoute Responding<TOutcome>(
        this TakingRoute<ValueTuple> route,
        Func<CancellationToken, Task<TOutcome>> tokenAsOutcome,
        Func<dynamic, IResult> outcomeAsResult
    )
        where TOutcome : IOneOf =>
        new RespondingRoute<ValueTuple>(
            route,
            new MissingHttpAnswer("Its method has several outcomes. Name an answer for each one, in their order.")
        );
}
