using System.Security.Claims;
using AspDeck.Route;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Tests.Route;

/// <summary>
/// Route that gives everyone at /cookie a cookie to log in with.
/// </summary>
public sealed class CookieRoute(params ClaimsIdentity[] identities) : RouteEnvelope(
    new JoinedRoute(
        new AsRoute(builder =>
            builder.Services
                .AddAuthentication("Cookies")
                .AddCookie("Cookies")
        ),
        new Get(
            "/cookie",
            () =>
                Results.SignIn(
                    new ClaimsPrincipal(identities),
                    authenticationScheme: "Cookies"
                )
        )
    )
)
{
    /// <summary>
    /// Route whose cookie contains this login name and these roles.
    /// </summary>
    public CookieRoute(string loginName, params string[] roles) : this(
        new ClaimsIdentity(
            roles.Select(role => new Claim(ClaimTypes.Role, role)),
            loginName
        )
    )
    { }
}
