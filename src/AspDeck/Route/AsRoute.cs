using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace AspDeck.Route;

/// <summary>
/// Route made of functions.
/// </summary>
public sealed class AsRoute(
    Action<WebApplicationBuilder> configure,
    Action<IEndpointRouteBuilder> map
) : RouteEnvelope(configure, map)
{
    /// <summary>
    /// Route that doesn't answer any request.
    /// </summary>
    public AsRoute(Action<WebApplicationBuilder> configure) : this(configure, _ => { })
    { }
}
