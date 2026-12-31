namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that a function makes when the app starts.
/// </summary>
// The function runs once. If it throws, the app doesn't start.
public sealed class LazyIngredient(Lazy<IIngredient> ingredient) : IngredientEnvelope(
    builder => ingredient.Value.Configure(builder),
    (app, place) => ingredient.Value.Configure(app, place)
)
{
    /// <summary>
    /// Ingredient made by the given function.
    /// </summary>
    public LazyIngredient(Func<IIngredient> ingredient) : this(new Lazy<IIngredient>(ingredient))
    { }
}
