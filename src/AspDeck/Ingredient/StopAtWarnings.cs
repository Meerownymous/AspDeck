using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that keeps an app from starting if there is a reason for a StartWarning.
/// </summary>
// The app already listens for a moment before it stops.
public sealed class StopAtWarnings() : IngredientEnvelope(
    new AsIngredient(builder =>
        builder.Services.AddKeyedSingleton<string>(typeof(StopAtWarnings), nameof(StopAtWarnings))
    )
);
