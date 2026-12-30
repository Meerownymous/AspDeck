using Microsoft.Extensions.Hosting;

namespace AspDeck.Feature;

/// <summary>
/// Feature that only applies in production.
/// </summary>
public sealed class InProduction<TOptions>(IFeature<TOptions> inner) : FeatureEnvelope<TOptions>(
    new InEnvironment<TOptions>(Environments.Production, inner)
);
