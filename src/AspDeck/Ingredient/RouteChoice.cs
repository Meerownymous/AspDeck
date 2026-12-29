using Microsoft.AspNetCore.Builder;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that chooses the route of each request no file answers.
/// </summary>
public sealed class RouteChoice() : IngredientEnvelope(
    new AsIngredient(Place.Files, app => app.UseRouting())
);
