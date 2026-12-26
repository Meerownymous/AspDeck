using AspDeck.Host;
using AspDeck.Ingredient;
using AspDeck.Route;

namespace AspDeck.Tests.Host;

/// <summary>
/// App that answers a POST request to /drinks with the result of a function.
/// </summary>
public sealed class PostApp(string url, Delegate answer, params IIngredient[] ingredients) : HostEnvelope(
    () =>
        new WebApp(
            new Url(url),
            new Routes(new Post("/drinks", answer)),
            new JoinedIngredient(ingredients)
        )
);
