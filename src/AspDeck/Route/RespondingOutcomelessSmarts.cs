using System.Runtime.CompilerServices;
using AspDeck.Http;

namespace AspDeck.Route;

public static partial class RespondingSmarts
{
    /// <summary>
    /// Route that answers when a method without an outcome is done.
    /// </summary>
    public static IRoute Responding(
        this TakingRoute<ValueTuple> route,
        Action work,
        ICaseAnswer answer
    ) =>
        new RespondingRoute<ValueTuple>(
            route,
            new OutcomelessHttpAnswer(work, answer)
        );

    /// <summary>
    /// Route that answers when an asynchronous method without an outcome is done.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding(
        this TakingRoute<ValueTuple> route,
        Func<Task> work,
        ICaseAnswer answer
    ) =>
        new RespondingRoute<ValueTuple>(
            route,
            new OutcomelessHttpAnswer(work, answer)
        );

    /// <summary>
    /// Route that answers when a method that takes a CancellationToken and has no outcome is done.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding(
        this TakingRoute<ValueTuple> route,
        Func<CancellationToken, Task> work,
        ICaseAnswer answer
    ) =>
        new RespondingRoute<ValueTuple>(
            route,
            new OutcomelessHttpAnswer(work, answer)
        );

    /// <summary>
    /// Route that answers when a method without an outcome is done.
    /// </summary>
    public static IRoute Responding<T>(
        this TakingRoute<T> route,
        Action<T> work,
        ICaseAnswer answer
    ) =>
        new RespondingRoute<T>(
            route,
            new OutcomelessHttpAnswer<T>(
                new TakingRoute<T>.TakenValue(route),
                work,
                answer
            )
        );

    /// <summary>
    /// Route that answers when an asynchronous method without an outcome is done.
    /// </summary>
    public static IRoute Responding<T>(
        this TakingRoute<T> route,
        Func<T, Task> work,
        ICaseAnswer answer
    ) =>
        new RespondingRoute<T>(
            route,
            new OutcomelessHttpAnswer<T>(
                new TakingRoute<T>.TakenValue(route),
                work,
                answer
            )
        );

    /// <summary>
    /// Route that answers when a method that takes a CancellationToken and has no outcome is done.
    /// </summary>
    public static IRoute Responding<T>(
        this TakingRoute<T> route,
        Func<T, CancellationToken, Task> work,
        ICaseAnswer answer
    ) =>
        new RespondingRoute<T>(
            route,
            new OutcomelessHttpAnswer<T>(
                new TakingRoute<T>.TakenValue(route),
                work,
                answer
            )
        );

    /// <summary>
    /// Route that answers when a method without an outcome is done.
    /// </summary>
    public static IRoute Responding<T0, T1>(
        this TakingRoute<(T0, T1)> route,
        Action<T0, T1> work,
        ICaseAnswer answer
    ) =>
        new RespondingRoute<(T0, T1)>(
            route,
            new OutcomelessHttpAnswer<T0, T1>(
                new TakingRoute<(T0, T1)>.TakenValue(route),
                work,
                answer
            )
        );

    /// <summary>
    /// Route that answers when an asynchronous method without an outcome is done.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<T0, T1>(
        this TakingRoute<(T0, T1)> route,
        Func<T0, T1, Task> work,
        ICaseAnswer answer
    ) =>
        new RespondingRoute<(T0, T1)>(
            route,
            new OutcomelessHttpAnswer<T0, T1>(
                new TakingRoute<(T0, T1)>.TakenValue(route),
                work,
                answer
            )
        );

    /// <summary>
    /// Route that answers when a method that takes a CancellationToken and has no outcome is done.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<T0, T1>(
        this TakingRoute<(T0, T1)> route,
        Func<T0, T1, CancellationToken, Task> work,
        ICaseAnswer answer
    ) =>
        new RespondingRoute<(T0, T1)>(
            route,
            new OutcomelessHttpAnswer<T0, T1>(
                new TakingRoute<(T0, T1)>.TakenValue(route),
                work,
                answer
            )
        );

    /// <summary>
    /// Route that answers when a method without an outcome is done.
    /// </summary>
    public static IRoute Responding<T0, T1, T2>(
        this TakingRoute<(T0, T1, T2)> route,
        Action<T0, T1, T2> work,
        ICaseAnswer answer
    ) =>
        new RespondingRoute<(T0, T1, T2)>(
            route,
            new OutcomelessHttpAnswer<T0, T1, T2>(
                new TakingRoute<(T0, T1, T2)>.TakenValue(route),
                work,
                answer
            )
        );

    /// <summary>
    /// Route that answers when an asynchronous method without an outcome is done.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<T0, T1, T2>(
        this TakingRoute<(T0, T1, T2)> route,
        Func<T0, T1, T2, Task> work,
        ICaseAnswer answer
    ) =>
        new RespondingRoute<(T0, T1, T2)>(
            route,
            new OutcomelessHttpAnswer<T0, T1, T2>(
                new TakingRoute<(T0, T1, T2)>.TakenValue(route),
                work,
                answer
            )
        );

    /// <summary>
    /// Route that answers when a method that takes a CancellationToken and has no outcome is done.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<T0, T1, T2>(
        this TakingRoute<(T0, T1, T2)> route,
        Func<T0, T1, T2, CancellationToken, Task> work,
        ICaseAnswer answer
    ) =>
        new RespondingRoute<(T0, T1, T2)>(
            route,
            new OutcomelessHttpAnswer<T0, T1, T2>(
                new TakingRoute<(T0, T1, T2)>.TakenValue(route),
                work,
                answer
            )
        );

    /// <summary>
    /// Route that answers when a method without an outcome is done.
    /// </summary>
    public static IRoute Responding<T0, T1, T2, T3>(
        this TakingRoute<(T0, T1, T2, T3)> route,
        Action<T0, T1, T2, T3> work,
        ICaseAnswer answer
    ) =>
        new RespondingRoute<(T0, T1, T2, T3)>(
            route,
            new OutcomelessHttpAnswer<T0, T1, T2, T3>(
                new TakingRoute<(T0, T1, T2, T3)>.TakenValue(route),
                work,
                answer
            )
        );

    /// <summary>
    /// Route that answers when an asynchronous method without an outcome is done.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<T0, T1, T2, T3>(
        this TakingRoute<(T0, T1, T2, T3)> route,
        Func<T0, T1, T2, T3, Task> work,
        ICaseAnswer answer
    ) =>
        new RespondingRoute<(T0, T1, T2, T3)>(
            route,
            new OutcomelessHttpAnswer<T0, T1, T2, T3>(
                new TakingRoute<(T0, T1, T2, T3)>.TakenValue(route),
                work,
                answer
            )
        );

    /// <summary>
    /// Route that answers when a method that takes a CancellationToken and has no outcome is done.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<T0, T1, T2, T3>(
        this TakingRoute<(T0, T1, T2, T3)> route,
        Func<T0, T1, T2, T3, CancellationToken, Task> work,
        ICaseAnswer answer
    ) =>
        new RespondingRoute<(T0, T1, T2, T3)>(
            route,
            new OutcomelessHttpAnswer<T0, T1, T2, T3>(
                new TakingRoute<(T0, T1, T2, T3)>.TakenValue(route),
                work,
                answer
            )
        );

    /// <summary>
    /// Route that answers when a method without an outcome is done.
    /// </summary>
    public static IRoute Responding<T0, T1, T2, T3, T4>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Action<T0, T1, T2, T3, T4> work,
        ICaseAnswer answer
    ) =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new OutcomelessHttpAnswer<T0, T1, T2, T3, T4>(
                new TakingRoute<(T0, T1, T2, T3, T4)>.TakenValue(route),
                work,
                answer
            )
        );

    /// <summary>
    /// Route that answers when an asynchronous method without an outcome is done.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<T0, T1, T2, T3, T4>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, Task> work,
        ICaseAnswer answer
    ) =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new OutcomelessHttpAnswer<T0, T1, T2, T3, T4>(
                new TakingRoute<(T0, T1, T2, T3, T4)>.TakenValue(route),
                work,
                answer
            )
        );

    /// <summary>
    /// Route that answers when a method that takes a CancellationToken and has no outcome is done.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public static IRoute Responding<T0, T1, T2, T3, T4>(
        this TakingRoute<(T0, T1, T2, T3, T4)> route,
        Func<T0, T1, T2, T3, T4, CancellationToken, Task> work,
        ICaseAnswer answer
    ) =>
        new RespondingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new OutcomelessHttpAnswer<T0, T1, T2, T3, T4>(
                new TakingRoute<(T0, T1, T2, T3, T4)>.TakenValue(route),
                work,
                answer
            )
        );
}
