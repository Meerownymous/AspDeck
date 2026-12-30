using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that changes how an app reads and writes JSON.
/// </summary>
// It throws during configuration if the app has another one.
public sealed class Json(Action<JsonSerializerOptions> configure) : IngredientEnvelope(
    new OnePerPurposeIngredient(
        "JSON rules",
        nameof(Json),
        new AsIngredient(builder =>
            builder.Services.ConfigureHttpJsonOptions(options => Change(options.SerializerOptions, configure))
        )
    )
)
{
    private static void Change(JsonSerializerOptions options, Action<JsonSerializerOptions> configure)
    {
        var converterSnapshot = options.Converters.ToArray();
        configure(options);
        foreach (
            var converter in
            converterSnapshot
                .Where(options.Converters.Remove)
                .ToArray()
        )
            options.Converters.Add(converter);
    }
}
