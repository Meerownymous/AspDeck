using System.Text.Json;
using AspDeck.Feature;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Ingredient;

/// <summary>
/// Rules by which an app reads and writes JSON.
/// </summary>
// Rules that no feature changes stay strict. If two of the given features change the same rule, the last one counts. It
// throws during configuration if the app has another one.
public sealed class JsonRules(params IFeature<JsonSerializerOptions>[] features) : IngredientEnvelope(
    new OnePerPurposeIngredient(
        "JSON rules",
        nameof(JsonRules),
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
        (options, environment) =>
        {
            var converterSnapshot = options.Converters.ToArray();
            inner.Configure(options, environment);
            foreach (
                var converter in
                converterSnapshot
                    .Where(options.Converters.Remove)
                    .ToArray()
            )
                options.Converters.Add(converter);
        }
    );
}
