using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;

namespace AspDeck.Http;

/// <summary>
/// Answer whose endpoint lists each fixed status of its results.
/// </summary>
public sealed class StatusListingHttpAnswer<TOutcome, TResults>(
    IRequestValue<TOutcome> outcome,
    Func<TOutcome, IResult> outcomeAsResult,
    Action<EndpointBuilder> describe
) : HttpAnswerEnvelope(
    new OutcomeHttpAnswer<TOutcome>(
        outcome,
        outcomeAsResult,
        endpoint =>
        {
            TResults.PopulateMetadata(outcomeAsResult.Method, endpoint);
            describe(endpoint);
        }
    )
)
    where TResults : IEndpointMetadataProvider
{
    /// <summary>
    /// Lists nothing beside the results.
    /// </summary>
    public StatusListingHttpAnswer(
        IRequestValue<TOutcome> outcome,
        Func<TOutcome, IResult> outcomeAsResult
    ) : this(
        outcome,
        outcomeAsResult,
        _ => { }
    )
    { }
}
