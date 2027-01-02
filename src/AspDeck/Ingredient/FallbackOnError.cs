namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that logs an exception and answers 500 without details, also beside an OnError of the app.
/// </summary>
public sealed class FallbackOnError() : IngredientEnvelope(
    _ => { },
    new OnError().Configure
);
