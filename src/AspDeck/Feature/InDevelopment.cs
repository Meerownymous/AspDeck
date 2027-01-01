using Microsoft.Extensions.Hosting;

namespace AspDeck.Feature;

/// <summary>
/// Feature that only applies in development.
/// </summary>
public sealed class InDevelopment<TOptions>(IFeature<TOptions> inner) : FeatureEnvelope<TOptions>(
    new InEnvironment<TOptions>(Environments.Development, inner)
);

public static partial class InEnvironmentSmarts
{
    /// <summary>
    /// Feature that only applies in development.
    /// </summary>
    public static IFeature<TOptions> InDevelopment<TOptions>(this IFeature<TOptions> feature) =>
        new InDevelopment<TOptions>(feature);
}
