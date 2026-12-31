using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;

namespace AspDeck.Http;

/// <summary>
/// Value of a request that describes the 400 of its endpoint as a list of errors.
/// </summary>
public sealed class ProblemDescribingValue<T>(IRequestValue<T> inner) : RequestValueEnvelope<T>(
    inner.Value,
    endpoint =>
    {
        inner.Configure(endpoint);
        IEndpointConventionBuilder conventions = endpoint;
        conventions.Add(builder =>
        {
            RemoveEmptyRefusal(builder);
            builder.Metadata.Add(
                new ProducesResponseTypeMetadata(
                    StatusCodes.Status400BadRequest,
                    typeof(HttpValidationProblemDetails),
                    ["application/problem+json"]
                )
            );
        });
    }
)
{
    private static void RemoveEmptyRefusal(EndpointBuilder endpoint)
    {
        foreach (
            var refusal in
            endpoint.Metadata
                .OfType<IProducesResponseTypeMetadata>()
                .Where(answer => answer.StatusCode == StatusCodes.Status400BadRequest)
                .ToArray()
        )
            endpoint.Metadata.Remove(refusal);
    }
}
