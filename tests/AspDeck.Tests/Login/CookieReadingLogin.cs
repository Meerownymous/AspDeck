using AspDeck.Login;
using AspDeck.Route;

namespace AspDeck.Tests.Login;

/// <summary>
/// Login with a cookie of the app.
/// </summary>
public sealed class CookieReadingLogin() : LoginEnvelope(
    () => new JoinedRoute(),
    () => ["Cookies"],
    caller => caller.Identities.Any(identity => identity.AuthenticationType == "Cookies")
);
