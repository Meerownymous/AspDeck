using System.Security.Claims;
using AspDeck.Host;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Setting;
using AspDeck.Testing;
using Microsoft.AspNetCore.Builder;

namespace AspDeck.Tests.Host;

/// <summary>
/// App that answers a GET request to /claims with the claims of its client ada.
/// </summary>
public sealed class BasicAuthApp(
    string environment,
    string secret,
    params IIngredient[] ingredients
) : HostEnvelope(
    () =>
        new TestedApp(
            () => WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment }),
            new Routes(
                new Get(
                    "/claims",
                    (ClaimsPrincipal user) => user.Claims.Select(claim => claim.Value)
                )
            ),
            new BasicAuth(
                new GivenSettings(("ClientId", "ada"), ("Secret", secret))
            ),
            new JoinedIngredient(ingredients)
        )
)
{
    /// <summary>
    /// App in production.
    /// </summary>
    public BasicAuthApp(string secret, params IIngredient[] ingredients) : this("Production", secret, ingredients)
    { }
}
