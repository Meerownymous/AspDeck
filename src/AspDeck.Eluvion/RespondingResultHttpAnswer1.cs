using AspDeck.Http;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace AspDeck.Eluvion;

/// <summary>
/// Answer with a result of ASP.NET for the only outcome.
/// </summary>
public sealed class RespondingResultHttpAnswer<TOutcome, TResult>(
    IRequestValue<TOutcome> outcome,
    Func<TOutcome, TResult> outcomeAsResult
) : HttpAnswerEnvelope(
    new StatusListingHttpAnswer<TOutcome, Results<TResult, EmptyHttpResult>>(
        outcome,
        value => outcomeAsResult(value)
    )
)
    where TResult : IResult;
