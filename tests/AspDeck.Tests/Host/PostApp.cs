using AspDeck.Host;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;

namespace AspDeck.Tests.Host;

/// <summary>
/// App that answers a POST request to /drinks with the result of a function.
/// </summary>
public sealed class PostApp(Delegate answer, params IIngredient[] ingredients) : HostEnvelope(
    () =>
        new TestedApp(
            new Routes(new Post("/drinks", answer)),
            new JoinedIngredient(ingredients)
        )
);
