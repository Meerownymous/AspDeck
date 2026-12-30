using System.Collections.Concurrent;
using AspDeck.Route;

namespace AspDeck.Tests.Route;

/// <summary>
/// Routes that note the start of each request and the status of its answer in the given queue.
/// </summary>
public sealed class StatusNotingRoute(
    string name,
    ConcurrentQueue<string> notes,
    params IRoute[] routes
) : RouteEnvelope(
    new MiddlewareRoute(
        async (context, next) =>
        {
            notes.Enqueue($"{name} starts");
            await next(context);
            notes.Enqueue($"{name} ends with {context.Response.StatusCode}");
        },
        routes
    )
);
