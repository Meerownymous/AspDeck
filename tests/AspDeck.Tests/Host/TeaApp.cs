using AspDeck.Host;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Route;
using Microsoft.AspNetCore.Builder;

namespace AspDeck.Tests.Host;

/// <summary>
/// App that takes a cup at /cups, a refill at /refills and a tray at /trays, and answers with what it read.
/// </summary>
public sealed class TeaApp(string environment, params IIngredient[] ingredients) : HostEnvelope(
    () =>
        new TestedApp(
            () => WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment }),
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
    public TeaApp(params IIngredient[] ingredients) : this("Production", ingredients)
    { }
}
