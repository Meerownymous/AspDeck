using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using OneOf;

namespace AspDeck.Http;

/// <summary>
/// One answer for each of the three outcomes, with an ASP.NET result for the first.
/// </summary>
public sealed class RespondingMixedHttpAnswer<T0, T1, T2, TResult>(
    IRequestValue<OneOf<T0, T1, T2>> outcome,
    Func<T0, TResult> firstOutcomeAsResult,
    ICaseAnswer second,
    ICaseAnswer third
) : HttpAnswerEnvelope(
    new StatusListingHttpAnswer<OneOf<T0, T1, T2>, Results<TResult, EmptyHttpResult>>(
        outcome,
        value =>
            value.Match<IResult>(
                first => firstOutcomeAsResult(first),
                second.Result,
                third.Result
            ),
        endpoint =>
        {
            second.Describe<T1>(endpoint);
            third.Describe<T2>(endpoint);
        }
    )
)
    where TResult : IResult;
