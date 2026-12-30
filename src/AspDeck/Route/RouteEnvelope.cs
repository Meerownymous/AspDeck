using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace AspDeck.Route;

/// <summary>
/// Route made of the given functions.
/// </summary>
public abstract class RouteEnvelope(
    Action<WebApplicationBuilder> configure,
    Action<IEndpointRouteBuilder> map
) : IRoute
{
    /// <summary>
    /// Route that adds no services.
    /// </summary>
    public RouteEnvelope(Action<IEndpointRouteBuilder> map) : this(_ => { }, map)
    { }

    /// <summary>
    /// Route that behaves like the given one.
    /// </summary>
    public RouteEnvelope(IRoute inner) : this(inner.Configure, inner.Map)
    { }

    public void Configure(WebApplicationBuilder builder) => configure(builder);

    public void Map(IEndpointRouteBuilder endpoints) => map(endpoints);
}
