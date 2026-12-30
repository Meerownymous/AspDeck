namespace AspDeck.Feature;

/// <summary>
/// Smarts that limit a feature to one environment.
/// </summary>
public static class InEnvironmentSmarts
{
    /// <summary>
    /// Feature that only applies in the given environment.
    /// </summary>
    public static IFeature<TOptions> In<TOptions>(this IFeature<TOptions> feature, string environment) =>
        new InEnvironment<TOptions>(environment, feature);

    /// <summary>
    /// Feature that only applies in development.
    /// </summary>
    public static IFeature<TOptions> InDevelopment<TOptions>(this IFeature<TOptions> feature) =>
        new InDevelopment<TOptions>(feature);

    /// <summary>
    /// Feature that only applies in production.
    /// </summary>
    public static IFeature<TOptions> InProduction<TOptions>(this IFeature<TOptions> feature) =>
        new InProduction<TOptions>(feature);
}
