namespace AspDeck.Ingredient;

/// <summary>
/// Several ingredients as one, in the given order at each place.
/// </summary>
public sealed class JoinedIngredient(params IIngredient[] ingredients) : IngredientEnvelope(
    builder =>
    {
        foreach (var ingredient in ingredients)
            ingredient.Configure(builder);
    },
    (app, place) =>
    {
        foreach (var ingredient in ingredients)
            ingredient.Configure(app, place);
    }
);
