namespace AspDeck.Feature;

/// <summary>
/// Several features combined into one.
/// </summary>
public sealed class JoinedFeature<TOptions>(params IFeature<TOptions>[] features) : FeatureEnvelope<TOptions>(
    (options, environment) =>
    {
        foreach (var feature in features)
            feature.Configure(options, environment);
    }
);
