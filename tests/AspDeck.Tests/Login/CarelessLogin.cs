using System.Security.Claims;
using AspDeck.Login;
using AspDeck.Route;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Tests.Login;

/// <summary>
/// Login that recognizes everyone who used any login, but only names one of its two cookies.
/// </summary>
// A caller gets the other cookie at /cookie.
public sealed class CarelessLogin() : LoginEnvelope(
    () =>
        new JoinedRoute(
            new AsRoute(builder =>
                builder.Services
                    .AddAuthentication("Staff")
                    .AddCookie("Staff")
                    .AddCookie("Provider")
            ),
            new Get(
                "/cookie",
                () =>
                    Results.SignIn(
                        new ClaimsPrincipal(
                            new ClaimsIdentity("Provider")
                        ),
                        authenticationScheme: "Provider"
                    )
            )
        ),
    () => ["Staff"],
    caller => caller.Identities.Any(identity => identity.IsAuthenticated)
);
