using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace AspDeck;

/// <summary>
/// Route that answers requests on a path.
/// </summary>
public interface IRoute
{
    /// <summary>
    /// Adds the services and settings of this route.
    /// </summary>
    void Configure(WebApplicationBuilder builder);

    /// <summary>
    /// Adds this route to the given endpoints.
    /// </summary>
    void Map(IEndpointRouteBuilder endpoints);
}
