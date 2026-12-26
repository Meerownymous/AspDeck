using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that changes how an app reads and writes JSON.
/// </summary>
// It throws as it is configured if the app has another one.
public sealed class Json(Action<JsonSerializerOptions> configure) : IngredientEnvelope(
    new OnePerPurposeIngredient(
        "JSON settings",
        nameof(Json),
        new AsIngredient(builder =>
            builder.Services.ConfigureHttpJsonOptions(options => Change(options.SerializerOptions, configure))
        )
    )
)
{
    private static void Change(JsonSerializerOptions options, Action<JsonSerializerOptions> configure)
    {
        var earlierConverters = options.Converters.ToArray();
        configure(options);
        // The first converter that fits wins, so the earlier ones that remain go behind the new ones.
        foreach (
            var converter in
            earlierConverters
                .Where(options.Converters.Remove)
                .ToArray()
        )
            options.Converters.Add(converter);
    }
}
