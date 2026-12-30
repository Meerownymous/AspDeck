using AspDeck.Host;
using AspDeck.Ingredient;
using AspDeck.Login;
using AspDeck.Route;
using AspDeck.Setting;
using AspDeck.Testing;
using AspDeck.Tests.Route;
using Microsoft.AspNetCore.Builder;

namespace AspDeck.Tests.Host;

/// <summary>
/// App that only lets in its client ada and answers a GET request to /claims with the claims.
/// </summary>
public sealed class BasicAuthApp(
    string environment,
    string secret,
    IIngredient ingredient,
    params IRoute[] routes
) : HostEnvelope(
    () =>
        new TestedApp(
            () => WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment }),
            new Routes(
                new Closed(
                    new BasicAuthLogin(
                        new GivenSettings(("ClientId", "ada"), ("Secret", secret))
                    ),
                    new ClaimsRoute(),
                    new JoinedRoute(routes)
                )
            ),
            ingredient
        )
)
{
    /// <summary>
    /// App in production.
    /// </summary>
    public BasicAuthApp(string secret, IIngredient ingredient, params IRoute[] routes) : this(
        "Production",
        secret,
        ingredient,
        routes
    )
    { }

    /// <summary>
    /// App in production without extra ingredients.
    /// </summary>
    public BasicAuthApp(string secret, params IRoute[] routes) : this(secret, new JoinedIngredient(), routes)
    { }
}
