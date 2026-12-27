using Microsoft.Extensions.Hosting;

namespace AspDeck.Feature;

/// <summary>
/// Feature that works in production alone.
/// </summary>
public sealed class InProduction<TOptions>(IFeature<TOptions> inner) : FeatureEnvelope<TOptions>(
    new InEnvironment<TOptions>(Environments.Production, inner)
);
