using AspDeck.Host;
using AspDeck.Ingredient;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;

namespace AspDeck.Testing;

/// <summary>
/// Web app that runs in memory, without a port.
/// </summary>
// GetTestClient() of ASP.NET gives an HttpClient for it, once it has started.
public sealed class TestedApp(Func<WebApplicationBuilder> builder, params IIngredient[] ingredients) : HostEnvelope(
    () =>
        new WebApp(
            builder,
            new JoinedIngredient(ingredients),
            // It stands behind the app, so it replaces a server of the app.
            new AsIngredient(webApp => webApp.WebHost.UseTestServer())
        )
)
{
    /// <summary>
    /// Web app in memory on a standard builder.
    /// </summary>
    public TestedApp(params IIngredient[] ingredients) : this(() => WebApplication.CreateBuilder([]), ingredients)
    { }

    /// <summary>
    /// Web app in memory on the given builder.
    /// </summary>
    public TestedApp(WebApplicationBuilder builder, params IIngredient[] ingredients) : this(() => builder, ingredients)
    { }
}
