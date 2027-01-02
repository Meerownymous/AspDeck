using AspDeck.OpenId;
using AspDeck.Route;

namespace AspDeck.Tests.OpenId;

/// <summary>
/// Four routes of a login at a provider, and a Closed with the given routes.
/// </summary>
public sealed class ProviderRoutes(
    OpenIdLogin login,
    string loginPath,
    string logoutPath,
    params IRoute[] routes
) : RouteEnvelope(
    new JoinedRoute(
        new ProviderPages(login, loginPath, logoutPath),
        new Closed(login, routes)
    )
)
{
    /// <summary>
    /// Routes of a login at /login and /logout.
    /// </summary>
    public ProviderRoutes(OpenIdLogin login, params IRoute[] routes) : this(login, "/login", "/logout", routes)
    { }
}
