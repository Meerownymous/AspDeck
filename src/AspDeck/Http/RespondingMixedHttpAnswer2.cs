using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using OneOf;

namespace AspDeck.Http;

/// <summary>
/// One answer for each of the two outcomes, with an ASP.NET result for the first.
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
