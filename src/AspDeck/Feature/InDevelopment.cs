using Microsoft.Extensions.Hosting;

namespace AspDeck.Feature;

/// <summary>
/// Feature that works in development alone.
/// </summary>
public sealed class InDevelopment<TOptions>(IFeature<TOptions> inner) : FeatureEnvelope<TOptions>(
    new InEnvironment<TOptions>(Environments.Development, inner)
);
