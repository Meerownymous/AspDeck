using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc;

namespace AspDeck.Http;

/// <summary>
/// JSON body of a request.
/// </summary>
// A body that cannot be read refuses the request, as it does for a function that takes the same record.
// It throws as its endpoint is built if another value takes the body too.
public sealed class JsonBody<T>() : RequestValueEnvelope<T>(
    new ParameterRequestValue<T>(
        keep => ([FromBody] T body, HttpContext request) => keep(request, body),
        (endpoint, metadata) =>
        {
            RefuseSecondBody(endpoint);
            foreach (var part in metadata)
                endpoint.Metadata.Add(part);
            endpoint.Metadata.Add(
                new ProducesResponseTypeMetadata(
                    StatusCodes.Status400BadRequest,
                    typeof(HttpValidationProblemDetails),
                    ["application/problem+json"]
                )
            );
        }
    )
)
    where T : notnull
{
    private static void RefuseSecondBody(EndpointBuilder endpoint)
    {
        if (
            endpoint.Metadata
                .OfType<IAcceptsMetadata>()
                .Any()
        )
            throw new InvalidOperationException("It takes the body twice. Take one record with all its values.");
    }
}
