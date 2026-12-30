using System.Collections.Concurrent;
using AspDeck.Route;

namespace AspDeck.Tests.Route;

/// <summary>
/// Routes that note in the given queue when each request starts and which status its answer has.
/// </summary>
public sealed class StatusNotingRoute(
    string name,
    ConcurrentQueue<string> notes,
    params IRoute[] routes
) : RouteEnvelope(
    new Intercepted(
        async (context, next) =>
        {
            notes.Enqueue($"{name} starts");
            await next(context);
            notes.Enqueue($"{name} ends with {context.Response.StatusCode}");
        },
        routes
    )
);
