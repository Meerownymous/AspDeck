using AspDeck.Http;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;

namespace AspDeck.Eluvion;

/// <summary>
/// Answer whose endpoint lists each fixed status of its results.
/// </summary>
public sealed class StatusListingHttpAnswer<TOutcome, TResults>(
    IRequestValue<TOutcome> outcome,
    Func<TOutcome, IResult> outcomeAsResult
) : HttpAnswerEnvelope(
    new OutcomeHttpAnswer<TOutcome>(
        outcome,
        outcomeAsResult,
        endpoint => TResults.PopulateMetadata(outcomeAsResult.Method, endpoint)
    )
)
    where TResults : IEndpointMetadataProvider;
