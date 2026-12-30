using AspDeck.Route;
using Microsoft.AspNetCore.Builder;

namespace AspDeck.Tests.Route;

/// <summary>
/// Routes in a plain ASP.NET group under a path, without a RouteGroup.
/// </summary>
public sealed class UnmarkedGroup(string path, params IRoute[] routes) : RouteEnvelope(
    new JoinedRoute(routes).Configure,
    endpoints =>
        new JoinedRoute(routes)
            .Map(
                endpoints.MapGroup(path)
            )
);
