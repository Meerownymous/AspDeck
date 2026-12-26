using AspDeck.Ingredient;

namespace AspDeck.Route;

/// <summary>
/// Routes of an app.
/// </summary>
public sealed class Routes(params IRoute[] routes) : IngredientEnvelope(
    new AsIngredient(
        Place.Routes,
        app =>
        {
            foreach (var route in routes)
                route.Map(app);
        }
    )
);
