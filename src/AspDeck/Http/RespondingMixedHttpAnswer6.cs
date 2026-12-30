using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using OneOf;

namespace AspDeck.Http;

/// <summary>
/// One answer for each of the six outcomes, with an ASP.NET result for the first.
/// </summary>
public sealed class RespondingMixedHttpAnswer<T0, T1, T2, T3, T4, T5, TResult>(
    IRequestValue<OneOf<T0, T1, T2, T3, T4, T5>> outcome,
    Func<T0, TResult> firstOutcomeAsResult,
    ICaseAnswer second,
    ICaseAnswer third,
    ICaseAnswer fourth,
    ICaseAnswer fifth,
    ICaseAnswer sixth
) : HttpAnswerEnvelope(
    new StatusListingHttpAnswer<OneOf<T0, T1, T2, T3, T4, T5>, Results<TResult, EmptyHttpResult>>(
        outcome,
        value =>
            value.Match<IResult>(
                first => firstOutcomeAsResult(first),
                second.Result,
                third.Result,
                fourth.Result,
                fifth.Result,
                sixth.Result
            ),
        endpoint =>
        {
            second.Describe<T1>(endpoint);
            third.Describe<T2>(endpoint);
            fourth.Describe<T3>(endpoint);
            fifth.Describe<T4>(endpoint);
            sixth.Describe<T5>(endpoint);
        }
    )
)
    where TResult : IResult;
