using Microsoft.Extensions.Hosting;

namespace AspDeck;

/// <summary>
/// Feature that changes how a piece of an app works.
/// </summary>
public interface IFeature<TOptions>
{
    /// <summary>
    /// Changes the options for the given environment.
    /// </summary>
    void Configure(TOptions options, IHostEnvironment environment);
}
