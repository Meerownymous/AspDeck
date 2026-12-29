using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace AspDeck.Route;

/// <summary>
/// Routes under one path.
/// </summary>
public sealed class RouteGroup(string path, params IRoute[] routes) : RouteEnvelope(
    new JoinedRoute(routes).Configure,
    endpoints => MapUnderPath(path, new JoinedRoute(routes), endpoints)
)
{
    private static void MapUnderPath(string path, IRoute route, IEndpointRouteBuilder endpoints)
    {
        try
        {
            route.Map(
                endpoints
                    .MapGroup(path)
                    .WithMetadata(new GroupMember(Guid.NewGuid()))
            );
        }
        catch (Exception exception)
        {
            throw new InvalidOperationException($"In the group {path}: {exception.Message}", exception);
        }
    }
}
