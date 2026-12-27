using AspDeck.Login;
using AspDeck.Tests.Route;

namespace AspDeck.Tests.Login;

/// <summary>
/// Login by a cookie that everyone gets at /cookie, with the given roles.
/// </summary>
public sealed class RoleGivingCookieLogin(params string[] roles) : LoginEnvelope(
    () => new CookieRoute("Cookies", roles),
    () => ["Cookies"],
    caller => caller.Identities.Any(identity => identity.AuthenticationType == "Cookies")
);
