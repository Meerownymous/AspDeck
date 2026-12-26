using Tonga.Enumerable;

namespace AspDeck.Ingredient;

/// <summary>
/// Several ingredients as one, in the given order.
/// </summary>
public sealed class JoinedIngredient(IEnumerable<IIngredient> ingredients) : IngredientEnvelope(
    new AsIngredient(
        builder =>
        {
            foreach (var ingredient in ingredients)
                builder = ingredient.Configured(builder);
            return builder;
        },
        app =>
        {
            foreach (var ingredient in ingredients)
                app = ingredient.Configured(app);
            return app;
        }
    )
)
{
    /// <summary>
    /// Several ingredients as one, listed one by one.
    /// </summary>
    public JoinedIngredient(params IIngredient[] ingredients) : this(ingredients.AsEnumerable())
    { }
}