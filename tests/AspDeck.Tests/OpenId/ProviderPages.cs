using AspDeck.OpenId;
using AspDeck.Route;

namespace AspDeck.Tests.OpenId;

/// <summary>
/// Four routes of a login at a provider.
/// </summary>
public sealed class ProviderPages(OpenIdLogin login, string loginPath, string logoutPath) : RouteEnvelope(
    new JoinedRoute(
        new Get(loginPath, new LoginAnswer(login)),
        new Post($"{loginPath.TrimEnd('/')}/callback", new LoginCallbackAnswer(login)),
        new Post(logoutPath, new LogoutAnswer(login)),
        new Get($"{logoutPath}/callback", new LogoutCallbackAnswer(login))
    )
)
{
    /// <summary>
    /// Routes at /login and /logout.
    /// </summary>
    public ProviderPages(OpenIdLogin login) : this(login, "/login", "/logout")
    { }
}
