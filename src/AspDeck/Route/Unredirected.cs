using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace AspDeck.Route;

/// <summary>
/// Routes that answer over HTTP too, even if the app redirects to HTTPS.
/// </summary>
// The app doesn't start if the path of one of them has a parameter.
public sealed class Unredirected(params IRoute[] routes) : RouteEnvelope(
    new JoinedRoute(routes).Configure,
    endpoints =>
    {
        var group = endpoints.MapGroup("");
        RefuseParameters(group);
        new MarkedRoute(new RedirectRule(AllowsRedirect: false), routes)
            .Map(group);
    }
)
{
    private static void RefuseParameters(IEndpointConventionBuilder group) =>
        group.Finally(endpoint =>
        {
            foreach (var route in
                new[] { endpoint }
                    .OfType<RouteEndpointBuilder>()
                    .Where(route => route.RoutePattern.Parameters.Count > 0)
            )
                throw new InvalidOperationException(
                    $"The route {route.DisplayName} is {nameof(Unredirected)}, and its path has a parameter. "
                    + $"Give it a path without one, or leave the {nameof(Unredirected)} out."
                );
        });
}

/// <summary>
/// Smarts that let a route answer over HTTP.
/// </summary>
public static partial class UnredirectedSmarts
{
    /// <summary>
    /// Route that answers over HTTP too, even if the app redirects to HTTPS.
    /// </summary>
    public static IRoute Unredirected(this IRoute route) =>
        new Unredirected(route);
}
