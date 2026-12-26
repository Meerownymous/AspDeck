using Microsoft.AspNetCore.Routing;

namespace AspDeck;

/// <summary>
/// Route that answers requests on a path.
/// </summary>
public interface IRoute
{
    /// <summary>
    /// Adds this route to the given endpoints.
    /// </summary>
    void Map(IEndpointRouteBuilder endpoints);
}
