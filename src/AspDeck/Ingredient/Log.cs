using AspDeck.Feature;
using Microsoft.Extensions.Logging;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that sends the log of an app to the given targets alone.
/// </summary>
// Without a target the app logs nothing.
// It throws as it is configured if the app has another one.
public sealed class Log(params IFeature<ILoggingBuilder>[] targets) : IngredientEnvelope(
    new OnePerPurposeIngredient(
        "log",
        nameof(Log),
        new AsIngredient(builder =>
        {
            // ASP.NET brings targets of its own, such as the console.
            builder.Logging.ClearProviders();
            new JoinedFeature<ILoggingBuilder>(targets)
                .Configure(builder.Logging, builder.Environment);
        })
    )
);
