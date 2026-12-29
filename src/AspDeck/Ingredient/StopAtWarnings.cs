using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that keeps an app from starting if it has a reason for a StartWarning.
/// </summary>
// The exception names every reason. The app listens for a moment before it comes.
public sealed class StopAtWarnings() : IngredientEnvelope(
    new AsIngredient(builder =>
        builder.Services.AddKeyedSingleton<string>(typeof(StopAtWarnings), nameof(StopAtWarnings))
    )
);
