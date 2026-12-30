using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace AspDeck.Route;

/// <summary>
/// Route that throws if one of its endpoints passes requests on to another endpoint.
/// </summary>
public sealed class DynamicEndpointRefusingRoute(string ownerName, IRoute inner) : RouteEnvelope(
    inner.Configure,
    endpoints =>
    {
        var group = endpoints.MapGroup("");
        RefuseDynamicEndpoints(group, ownerName);
        inner.Map(group);
    }
)
{
    private static void RefuseDynamicEndpoints(IEndpointConventionBuilder group, string ownerName) =>
        group.Finally(endpoint =>
        {
            if (
                endpoint.Metadata
                    .OfType<IDynamicEndpointMetadata>()
                    .Any(metadata => metadata.IsDynamic)
            )
                throw new InvalidOperationException(
                    $"The route {endpoint.DisplayName} is in a {ownerName} and hands its requests to another endpoint, "
                    + $"which the {ownerName} does not reach. Map that endpoint itself."
                );
        });
}
