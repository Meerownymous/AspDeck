using AspDeck.Http;
using Eluvion;
using Eluvion.UseCase;

namespace AspDeck.Eluvion;

/// <summary>
/// Usual answer to the outcome of a use case that takes its wish from a request.
/// </summary>
public sealed class TakingHttpAnswer<TWish, TOutcome>(IRequestValue<TOutcome> outcome) : HttpAnswerEnvelope(
    new RespondingHttpAnswer<TOutcome>(outcome, new UsualCaseAnswer())
)
{
    private readonly IRequestValue<TOutcome> outcome = outcome;

    /// <summary>
    /// Usual answer to the outcome of the use case for the wish.
    /// </summary>
    public TakingHttpAnswer(IUseCase<TWish, TOutcome> useCase, IRequestValue<TWish> wish) : this(
        new MethodRequestValue<TWish, TOutcome>(wish, useCase.Yield)
    )
    { }

    /// <summary>
    /// Outcome of the use case for the wish from a request.
    /// </summary>
    public sealed class Outcome(TakingHttpAnswer<TWish, TOutcome> useCase) : RequestValueEnvelope<TOutcome>(useCase.outcome);
}

/// <summary>
/// Smarts that take the wish of a use case from a request.
/// </summary>
public static partial class TakingSmarts
{
    /// <summary>
    /// Usual answer to the outcome of a use case that needs nothing from a request.
    /// </summary>
    public static TakingHttpAnswer<ValueTuple, TOutcome> Taking<TOutcome>(
        this IUseCase<ValueTuple, TOutcome> useCase
    ) =>
        new TakingHttpAnswer<ValueTuple, TOutcome>(useCase, new EmptyRequestValue());

    /// <summary>
    /// Usual answer to the outcome of the use case for a wish from a request.
    /// </summary>
    public static TakingHttpAnswer<TWish, TOutcome> Taking<TWish, TOutcome>(
        this IUseCase<TWish, TOutcome> useCase,
        IRequestValue<TWish> wish
    ) =>
        new TakingHttpAnswer<TWish, TOutcome>(useCase, wish);

    /// <summary>
    /// Usual answer to the outcome of the use case for a wish made of one value from a request.
    /// </summary>
    public static TakingHttpAnswer<TWish, TOutcome> Taking<T, TWish, TOutcome>(
        this IUseCase<TWish, TOutcome> useCase,
        IRequestValue<T> value,
        Func<T, TWish> valueAsWish
    ) =>
        new TakingHttpAnswer<TWish, TOutcome>(
            useCase,
            new MethodRequestValue<T, TWish>(value, valueAsWish)
        );

    /// <summary>
    /// Usual answer to the outcome of the use case for a wish made of two values from a request.
    /// </summary>
    public static TakingHttpAnswer<TWish, TOutcome> Taking<T0, T1, TWish, TOutcome>(
        this IUseCase<TWish, TOutcome> useCase,
        IRequestValue<T0> first,
        IRequestValue<T1> second,
        Func<T0, T1, TWish> valuesAsWish
    ) =>
        new TakingHttpAnswer<TWish, TOutcome>(
            useCase,
            new MethodRequestValue<T0, T1, TWish>(
                new JoinedRequestValue<T0, T1>(first, second),
                valuesAsWish
            )
        );

    /// <summary>
    /// Usual answer to the outcome of the use case for a wish made of three values from a request.
    /// </summary>
    public static TakingHttpAnswer<TWish, TOutcome> Taking<T0, T1, T2, TWish, TOutcome>(
        this IUseCase<TWish, TOutcome> useCase,
        IRequestValue<T0> first,
        IRequestValue<T1> second,
        IRequestValue<T2> third,
        Func<T0, T1, T2, TWish> valuesAsWish
    ) =>
        new TakingHttpAnswer<TWish, TOutcome>(
            useCase,
            new MethodRequestValue<T0, T1, T2, TWish>(
                new JoinedRequestValue<T0, T1, T2>(first, second, third),
                valuesAsWish
            )
        );

    /// <summary>
    /// Usual answer to the outcome of the use case for a wish made of four values from a request.
    /// </summary>
    public static TakingHttpAnswer<TWish, TOutcome> Taking<T0, T1, T2, T3, TWish, TOutcome>(
        this IUseCase<TWish, TOutcome> useCase,
        IRequestValue<T0> first,
        IRequestValue<T1> second,
        IRequestValue<T2> third,
        IRequestValue<T3> fourth,
        Func<T0, T1, T2, T3, TWish> valuesAsWish
    ) =>
        new TakingHttpAnswer<TWish, TOutcome>(
            useCase,
            new MethodRequestValue<T0, T1, T2, T3, TWish>(
                new JoinedRequestValue<T0, T1, T2, T3>(first, second, third, fourth),
                valuesAsWish
            )
        );

    /// <summary>
    /// Usual answer to the outcome of the use case for a wish made of five values from a request.
    /// </summary>
    public static TakingHttpAnswer<TWish, TOutcome> Taking<T0, T1, T2, T3, T4, TWish, TOutcome>(
        this IUseCase<TWish, TOutcome> useCase,
        IRequestValue<T0> first,
        IRequestValue<T1> second,
        IRequestValue<T2> third,
        IRequestValue<T3> fourth,
        IRequestValue<T4> fifth,
        Func<T0, T1, T2, T3, T4, TWish> valuesAsWish
    ) =>
        new TakingHttpAnswer<TWish, TOutcome>(
            useCase,
            new MethodRequestValue<T0, T1, T2, T3, T4, TWish>(
                new JoinedRequestValue<T0, T1, T2, T3, T4>(first, second, third, fourth, fifth),
                valuesAsWish
            )
        );
}
