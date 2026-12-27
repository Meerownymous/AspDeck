using System.Security.Claims;
using AspDeck.Ingredient;
using AspDeck.Route;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Tests.Ingredient;

/// <summary>
/// Ingredient that logs in by cookie and hands one to everyone at /cookie.
/// </summary>
public sealed class CookieIngredient(string loginName, params string[] roles) : IngredientEnvelope(
    new JoinedIngredient(
        new AsIngredient(builder =>
            builder.Services
                .AddAuthentication("Cookies")
                .AddCookie("Cookies")
        ),
        new Routes(
            new Get(
                "/cookie",
                [AllowAnonymous] () =>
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
    )
);
