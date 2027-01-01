using AspDeck.Http;
using Eluvion;
using Eluvion.UseCase;

namespace AspDeck.Eluvion;

/// <summary>
/// Outcome of a use case that takes its wish from a request.
/// </summary>
public sealed class TakingUseCase<TWish, TOutcome>(
    IUseCase<TWish, TOutcome> useCase,
    IRequestValue<TWish> wish
) : RequestValueEnvelope<TOutcome>(new MethodRequestValue<TWish, TOutcome>(wish, useCase.Yield));

/// <summary>
/// Smarts that take the wish of a use case from a request.
/// </summary>
public static partial class TakingSmarts
{
    /// <summary>
    /// Outcome of the use case for a wish from a request.
    /// </summary>
    public static TakingUseCase<TWish, TOutcome> Taking<TWish, TOutcome>(
        this IUseCase<TWish, TOutcome> useCase,
        IRequestValue<TWish> wish
    ) =>
        new TakingUseCase<TWish, TOutcome>(useCase, wish);

    /// <summary>
    /// Outcome of the use case for a wish made of one value from a request.
    /// </summary>
    public static TakingUseCase<TWish, TOutcome> Taking<T, TWish, TOutcome>(
        this IUseCase<TWish, TOutcome> useCase,
        IRequestValue<T> value,
        Func<T, TWish> valueAsWish
    ) =>
        new TakingUseCase<TWish, TOutcome>(
            useCase,
            new MethodRequestValue<T, TWish>(value, valueAsWish)
        );

    /// <summary>
    /// Outcome of the use case for a wish made of two values from a request.
    /// </summary>
    public static TakingUseCase<TWish, TOutcome> Taking<T0, T1, TWish, TOutcome>(
        this IUseCase<TWish, TOutcome> useCase,
        IRequestValue<T0> first,
        IRequestValue<T1> second,
        Func<T0, T1, TWish> valuesAsWish
    ) =>
        new TakingUseCase<TWish, TOutcome>(
            useCase,
            new MethodRequestValue<T0, T1, TWish>(
                new JoinedRequestValue<T0, T1>(first, second),
                valuesAsWish
            )
        );

    /// <summary>
    /// Outcome of the use case for a wish made of three values from a request.
    /// </summary>
    public static TakingUseCase<TWish, TOutcome> Taking<T0, T1, T2, TWish, TOutcome>(
        this IUseCase<TWish, TOutcome> useCase,
        IRequestValue<T0> first,
        IRequestValue<T1> second,
        IRequestValue<T2> third,
        Func<T0, T1, T2, TWish> valuesAsWish
    ) =>
        new TakingUseCase<TWish, TOutcome>(
            useCase,
            new MethodRequestValue<T0, T1, T2, TWish>(
                new JoinedRequestValue<T0, T1, T2>(first, second, third),
                valuesAsWish
            )
        );

    /// <summary>
    /// Outcome of the use case for a wish made of four values from a request.
    /// </summary>
    public static TakingUseCase<TWish, TOutcome> Taking<T0, T1, T2, T3, TWish, TOutcome>(
        this IUseCase<TWish, TOutcome> useCase,
        IRequestValue<T0> first,
        IRequestValue<T1> second,
        IRequestValue<T2> third,
        IRequestValue<T3> fourth,
        Func<T0, T1, T2, T3, TWish> valuesAsWish
    ) =>
        new TakingUseCase<TWish, TOutcome>(
            useCase,
            new MethodRequestValue<T0, T1, T2, T3, TWish>(
                new JoinedRequestValue<T0, T1, T2, T3>(first, second, third, fourth),
                valuesAsWish
            )
        );

    /// <summary>
    /// Outcome of the use case for a wish made of five values from a request.
    /// </summary>
    public static TakingUseCase<TWish, TOutcome> Taking<T0, T1, T2, T3, T4, TWish, TOutcome>(
        this IUseCase<TWish, TOutcome> useCase,
        IRequestValue<T0> first,
        IRequestValue<T1> second,
        IRequestValue<T2> third,
        IRequestValue<T3> fourth,
        IRequestValue<T4> fifth,
        Func<T0, T1, T2, T3, T4, TWish> valuesAsWish
    ) =>
        new TakingUseCase<TWish, TOutcome>(
            useCase,
            new MethodRequestValue<T0, T1, T2, T3, T4, TWish>(
                new JoinedRequestValue<T0, T1, T2, T3, T4>(first, second, third, fourth, fifth),
                valuesAsWish
            )
        );
}
