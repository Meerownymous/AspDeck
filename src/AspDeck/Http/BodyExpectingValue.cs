using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;

namespace AspDeck.Http;

/// <summary>
/// Value of a request that throws if the HTTP method of its endpoint has no body, such as GET.
/// </summary>
// It throws when its endpoint is built.
public sealed class BodyExpectingValue<T>(string valueName, IRequestValue<T> inner) : RequestValueEnvelope<T>(
    inner.Value,
    endpoint =>
    {
        IEndpointConventionBuilder conventions = endpoint;
        conventions.Add(builder => RefuseBodilessMethod(valueName, builder));
        inner.Configure(endpoint);
    }
)
{
    private static void RefuseBodilessMethod(string valueName, EndpointBuilder endpoint)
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
                $"It takes a {valueName}, and {method} reads no body. "
                + "Take values of the path or the query, or use Post, Put or Patch."
            );
    }
}
