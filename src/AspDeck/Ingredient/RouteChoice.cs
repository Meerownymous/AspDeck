using Microsoft.AspNetCore.Builder;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that chooses the route of a request inside the error handling.
/// </summary>
public sealed class RouteChoice() : IngredientEnvelope(
    new AsIngredient(Place.OnError, app => app.UseRouting())
);
