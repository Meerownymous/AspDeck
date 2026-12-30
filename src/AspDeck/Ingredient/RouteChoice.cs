using Microsoft.AspNetCore.Builder;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that chooses the route for each request that no file answers.
/// </summary>
public sealed class RouteChoice() : IngredientEnvelope(
    new AsIngredient(Place.Files, app => app.UseRouting())
);
