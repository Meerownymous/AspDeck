namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that logs an exception and answers 500 without details, and that also works together with an OnError of the
/// app.
/// </summary>
public sealed class FallbackOnError() : IngredientEnvelope(
    _ => { },
    new OnError().Configure
);
