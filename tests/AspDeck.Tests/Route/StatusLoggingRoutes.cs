using AspDeck.Route;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AspDeck.Tests.Route;

/// <summary>
/// Routes that log the status of each answer.
/// </summary>
public sealed class StatusLoggingRoutes(params IRoute[] routes) : RouteEnvelope(
    new MiddlewareRoute(
        async (context, next) =>
        {
            await next(context);
            context.RequestServices
                .GetRequiredService<ILogger<StatusLoggingRoutes>>()
                .LogInformation(
                    "The answer has the status {Status}.",
                    context.Response.StatusCode
                );
        },
        routes
    )
);
