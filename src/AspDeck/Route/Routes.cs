using AspDeck.Ingredient;

namespace AspDeck.Route;

/// <summary>
/// Routes of an app.
/// </summary>
public sealed class Routes(params IRoute[] routes) : IngredientEnvelope(
    new AsIngredient(Place.Routes, new JoinedRoute(routes).Map)
);
