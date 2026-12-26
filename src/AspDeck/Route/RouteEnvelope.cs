using Microsoft.AspNetCore.Routing;

namespace AspDeck.Route;

/// <summary>
/// Route that is made of the given function.
/// </summary>
public abstract class RouteEnvelope(Action<IEndpointRouteBuilder> map) : IRoute
{
    /// <summary>
    /// Route that behaves as the given object.
    /// </summary>
    public RouteEnvelope(IRoute inner) : this(inner.Map)
    { }

    public void Map(IEndpointRouteBuilder endpoints) => map(endpoints);
}
