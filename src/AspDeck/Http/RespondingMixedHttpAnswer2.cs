using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using OneOf;

namespace AspDeck.Http;

/// <summary>
/// Answers to two outcomes, the first one a result of ASP.NET.
/// </summary>
public sealed class RespondingMixedHttpAnswer<T0, T1, TResult>(
    IRequestValue<OneOf<T0, T1>> outcome,
    Func<T0, TResult> firstOutcomeAsResult,
    ICaseAnswer second
) : HttpAnswerEnvelope(
    new StatusListingHttpAnswer<OneOf<T0, T1>, Results<TResult, EmptyHttpResult>>(
        outcome,
        value =>
            value.Match<IResult>(
                first => firstOutcomeAsResult(first),
                second.Result
            ),
        second.Describe<T1>
    )
)
    where TResult : IResult;
