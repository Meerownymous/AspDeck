namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that refuses a pause below a millisecond or above 49 days.
/// </summary>
public sealed class VerifiedPause(string name, TimeSpan pause) : IngredientEnvelope(
    new AsIngredient(_ => RefuseUselessPause(name, pause))
)
{
    private const int MIN_PAUSE_MILLISECONDS = 1;
    private const int MAX_PAUSE_DAYS = 49;

    private static void RefuseUselessPause(string name, TimeSpan pause)
    {
        if (pause < TimeSpan.FromMilliseconds(MIN_PAUSE_MILLISECONDS) || pause > TimeSpan.FromDays(MAX_PAUSE_DAYS))
            throw new InvalidOperationException(
                $"The {name} has a pause of {pause}. "
                + $"It needs one between {MIN_PAUSE_MILLISECONDS} millisecond and {MAX_PAUSE_DAYS} days."
            );
    }
}
