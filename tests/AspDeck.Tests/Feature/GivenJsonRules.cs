using System.Text.Json;
using AspDeck.Feature;

namespace AspDeck.Tests.Feature;

/// <summary>
/// Feature that changes the JSON rules with the given function.
/// </summary>
public sealed class GivenJsonRules(Action<JsonSerializerOptions> configure) : FeatureEnvelope<JsonSerializerOptions>(
    (options, _) => configure(options)
);
