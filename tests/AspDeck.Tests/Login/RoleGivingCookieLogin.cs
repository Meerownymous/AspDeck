using AspDeck.Login;
using AspDeck.Tests.Route;

namespace AspDeck.Tests.Login;

/// <summary>
/// Login with a cookie that everyone can get at /cookie, with the given roles.
/// </summary>
public sealed class RoleGivingCookieLogin(params string[] roles) : LoginEnvelope(
    () => new CookieRoute("Cookies", roles),
    new CookieReadingLogin().Schemes,
    new CookieReadingLogin().Knows
);
