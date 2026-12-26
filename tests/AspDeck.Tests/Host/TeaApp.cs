using AspDeck.Host;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Tests.Route;
using Microsoft.AspNetCore.Builder;

namespace AspDeck.Tests.Host;

/// <summary>
/// App that takes a cup at /cups, a refill at /refills and a tray at /trays, and answers with what it read.
/// </summary>
public sealed class TeaApp(string environment, string url, params IIngredient[] ingredients) : HostEnvelope(
    () =>
        new WebApp(
            () => WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment }),
            new Url(url),
            new Routes(
                new Post("/cups", (Cup cup) => $"{cup}"),
                new Post("/refills", (Refill refill) => $"{refill}"),
                new Post("/trays", (Tray tray) => $"{tray.Table}")
            ),
            new JoinedIngredient(ingredients)
        )
)
{
    /// <summary>
    /// App in production.
    /// </summary>
    public TeaApp(string url, params IIngredient[] ingredients) : this("Production", url, ingredients)
    { }
}
