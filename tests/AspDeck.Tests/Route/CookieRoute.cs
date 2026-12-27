using System.Security.Claims;
using AspDeck.Route;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Tests.Route;

/// <summary>
/// Route that hands everyone at /cookie a cookie to log in with.
/// </summary>
public sealed class CookieRoute(string loginName, params string[] roles) : RouteEnvelope(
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
                    new ClaimsPrincipal(
                        new ClaimsIdentity(
                            roles.Select(role => new Claim(ClaimTypes.Role, role)),
                            loginName
                        )
                    ),
                    authenticationScheme: "Cookies"
                )
        )
    )
);
