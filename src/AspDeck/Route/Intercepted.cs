using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace AspDeck.Route;

/// <summary>
/// Routes with middleware of their own.
/// </summary>
// It runs behind each login and limit, wherever they stand. With a ShortCircuit, ASP.NET skips those and it still runs.
// Of several around a route, the outer one runs first.
public sealed class Intercepted(
    Func<HttpContext, RequestDelegate, Task> middleware,
    params IRoute[] routes
) : RouteEnvelope(
    new JoinedRoute(routes).Configure,
    endpoints =>
    {
        var group = endpoints.MapGroup("");
        AddMiddleware(group, middleware);
        new DynamicEndpointRefusingRoute(
            $"block {nameof(Intercepted)}",
            new JoinedRoute(routes)
        ).Map(group);
    }
)
{
    private static void AddMiddleware(
        IEndpointConventionBuilder group,
        Func<HttpContext, RequestDelegate, Task> middleware
    ) =>
        group.Finally(endpoint =>
        {
            if (endpoint.RequestDelegate is { } answer)
                endpoint.RequestDelegate = context => middleware(context, answer);
        });
}
