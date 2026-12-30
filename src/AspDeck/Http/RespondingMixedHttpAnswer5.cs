using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using OneOf;

namespace AspDeck.Http;

/// <summary>
/// Answers to five outcomes, the first one a result of ASP.NET.
/// </summary>
public sealed class RespondingMixedHttpAnswer<T0, T1, T2, T3, T4, TResult>(
    IRequestValue<OneOf<T0, T1, T2, T3, T4>> outcome,
    Func<T0, TResult> firstOutcomeAsResult,
    ICaseAnswer second,
    ICaseAnswer third,
    ICaseAnswer fourth,
    ICaseAnswer fifth
) : HttpAnswerEnvelope(
    new StatusListingHttpAnswer<OneOf<T0, T1, T2, T3, T4>, Results<TResult, EmptyHttpResult>>(
        outcome,
        value =>
            value.Match<IResult>(
                first => firstOutcomeAsResult(first),
                second.Result,
                third.Result,
                fourth.Result,
                fifth.Result
            ),
        endpoint =>
        {
            second.Describe<T1>(endpoint);
            third.Describe<T2>(endpoint);
            fourth.Describe<T3>(endpoint);
            fifth.Describe<T4>(endpoint);
        }
    )
)
    where TResult : IResult;
