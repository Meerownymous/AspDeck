using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace AspDeck.Route;

/// <summary>
/// Routes under one path.
/// </summary>
public sealed class RouteGroup(string path, params IRoute[] routes) : RouteEnvelope(
    endpoints => MapUnderPath(path, new JoinedRoute(routes), endpoints)
)
{
    private static void MapUnderPath(string path, IRoute route, IEndpointRouteBuilder endpoints)
    {
        try
        {
            route.Map(
                endpoints.MapGroup(path)
            );
        }
        catch (InvalidOperationException exception)
        {
            // A route knows its own part of the path alone.
            throw new InvalidOperationException($"In the group {path}: {exception.Message}", exception);
        }
    }
}
