using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Routing;

namespace AspDeck.Route;

/// <summary>
/// Routes with middleware of their own.
/// </summary>
// It runs behind each login and limit, wherever they stand. With a ShortCircuit, ASP.NET skips those and it still runs.
// Of several around a route, the outer one runs first. Yet each function runs ahead of each filter.
public sealed class Intercepted : RouteEnvelope
{
    private Intercepted(Action<IEndpointConventionBuilder> intercept, IRoute[] routes) : base(
        new JoinedRoute(routes).Configure,
        endpoints =>
        {
            var group = endpoints.MapGroup("");
            intercept(group);
            new DynamicEndpointRefusingRoute(
                $"block {nameof(Intercepted)}",
                new JoinedRoute(routes)
            ).Map(group);
        }
    )
    { }

    /// <summary>
    /// Routes with a function around each request.
    /// </summary>
    public Intercepted(Func<HttpContext, RequestDelegate, Task> middleware, params IRoute[] routes) : this(
        group => AddMiddleware(group, middleware),
        routes
    )
    { }

    /// <summary>
    /// Routes with a filter of ASP.NET.
    /// </summary>
    // An app does not start with a route inside that may miss the filter, such as a file of MapStaticAssets.
    public Intercepted(IEndpointFilter filter, params IRoute[] routes) : this(
        group =>
        {
            var unfiltered = new object();
            AddFilter(group, filter, unfiltered);
            RefuseUnfiltered(group, unfiltered);
        },
        routes
    )
    { }

    private static void AddMiddleware(
        IEndpointConventionBuilder group,
        Func<HttpContext, RequestDelegate, Task> middleware
    ) =>
        group.Finally(endpoint =>
        {
            if (endpoint.RequestDelegate is { } answer)
                endpoint.RequestDelegate = context => middleware(context, answer);
        });

    private static void AddFilter(IEndpointConventionBuilder group, IEndpointFilter filter, object unfiltered) =>
        group.Add(endpoint =>
        {
            var answerSnapshot = endpoint.RequestDelegate;
            endpoint.Metadata.Add(unfiltered);
            endpoint.FilterFactories.Add((_, next) =>
            {
                if (endpoint.RequestDelegate == answerSnapshot)
                    endpoint.Metadata.Remove(unfiltered);
                return call => filter.InvokeAsync(call, next);
            });
        });

    private static void RefuseUnfiltered(IEndpointConventionBuilder group, object unfiltered) =>
        group.Finally(endpoint =>
        {
            if (endpoint.Metadata.Contains(unfiltered) || IsController(endpoint.Metadata))
                throw new InvalidOperationException(
                    $"The route {PathOrName(endpoint)} is in a block {nameof(Intercepted)} with a filter, "
                    + "and could answer without it. Hand the block a function: (context, next) => …"
                );
        });

    private static bool IsController(IEnumerable<object> metadata) =>
        metadata
            .OfType<ActionDescriptor>()
            .Any();

    private static string PathOrName(EndpointBuilder endpoint) =>
        new[] { endpoint }
            .OfType<RouteEndpointBuilder>()
            .Select(route => $"{route.RoutePattern.RawText}")
            .Append($"{endpoint.DisplayName}")
            .First();
}
