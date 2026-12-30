using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace AspDeck.Http;

/// <summary>
/// JSON body of a request.
/// </summary>
// If the body can't be read, the request is refused, just like for a function that takes the same record. If two values
// take the body, or if the HTTP method has none, such as GET, it throws when its endpoint is built.
public sealed class JsonBody<T>() : RequestValueEnvelope<T>(
    new ParameterRequestValue<T>(
        keep => ([FromBody] T body, HttpContext request) => keep(request, body),
        (endpoint, metadata) =>
        {
            RefuseBodilessMethod(endpoint);
            RemoveEmptyRefusal(endpoint);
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
    private static void RefuseBodilessMethod(EndpointBuilder endpoint)
    {
        foreach (
            var method in
            new BodilessHttpMethods(
                endpoint.Metadata
                    .OfType<IHttpMethodMetadata>()
                    .SelectMany(metadata => metadata.HttpMethods)
            )
        )
            throw new InvalidOperationException(
                $"It takes a JsonBody, and {method} reads no body. "
                + "Take values of the path or the query, or use Post, Put or Patch."
            );
    }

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
