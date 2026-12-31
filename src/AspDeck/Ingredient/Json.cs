using System.Text.Json;
using AspDeck.Feature;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that changes how an app reads and writes JSON.
/// </summary>
// Rules that no feature changes stay strict. If two of the given features change the same rule, the last one counts. It
// throws during configuration if the app has another one.
public sealed class Json(params IFeature<JsonSerializerOptions>[] features) : IngredientEnvelope(
    new OnePerPurposeIngredient(
        "JSON rules",
        nameof(Json),
        new AsIngredient(builder =>
            builder.Services.ConfigureHttpJsonOptions(options =>
                new JoinedFeature<JsonSerializerOptions>(
                    features
                        .Select(feature => new ConverterPreferringFeature(feature))
                        .ToArray<IFeature<JsonSerializerOptions>>()
                ).Configure(options.SerializerOptions, builder.Environment)
            )
        )
    )
)
{
    private sealed class ConverterPreferringFeature(
        IFeature<JsonSerializerOptions> inner
    ) : FeatureEnvelope<JsonSerializerOptions>(
        (options, environment) => PutConvertersFirst(inner, options, environment)
    )
    {
        private static void PutConvertersFirst(
            IFeature<JsonSerializerOptions> feature,
            JsonSerializerOptions options,
            IHostEnvironment environment
        )
        {
            var converterSnapshot = options.Converters.ToArray();
            feature.Configure(options, environment);
            foreach (
                var converter in
                converterSnapshot
                    .Where(options.Converters.Remove)
                    .ToArray()
            )
                options.Converters.Add(converter);
        }
    }
}
