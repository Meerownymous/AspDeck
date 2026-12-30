using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using OneOf;

namespace AspDeck.Http;

/// <summary>
/// One ASP.NET result for each of the two outcomes.
/// </summary>
public sealed class RespondingResultHttpAnswer<TCase0, TCase1, TResult0, TResult1>(
    IRequestValue<OneOf<TCase0, TCase1>> outcome,
    Func<TCase0, TResult0> firstOutcomeAsResult,
    Func<TCase1, TResult1> secondOutcomeAsResult
) : HttpAnswerEnvelope(
    new StatusListingHttpAnswer<OneOf<TCase0, TCase1>, Results<TResult0, TResult1>>(
        outcome,
        value =>
            value.Match<IResult>(
                first => firstOutcomeAsResult(first),
                second => secondOutcomeAsResult(second)
            )
    )
)
    where TResult0 : IResult
    where TResult1 : IResult;
