namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that logs an exception and answers 500 without details, beside an OnError of the app.
/// </summary>
public sealed class FallbackOnError() : IngredientEnvelope(
    // It leaves out the services of the OnError, for they claim the error handling for one ingredient alone.
    _ => { },
    new OnError().Configure
);
