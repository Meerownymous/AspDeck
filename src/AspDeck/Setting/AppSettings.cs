using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Hosting;

namespace AspDeck.Setting;

/// <summary>
/// Settings from environment variables, user secrets and appsettings.json, the first of them that has a value.
/// </summary>
// User secrets count in development alone.
public sealed class AppSettings(Lazy<IHostApplicationBuilder> builder) : SettingsEnvelope(
    new ConfigurationSettings(
        () => builder.Value.Configuration,
        () => $"the environment {builder.Value.Environment.EnvironmentName}"
    )
)
{
    /// <summary>
    /// Settings that a standard builder finds.
    /// </summary>
    public AppSettings() : this(new Lazy<IHostApplicationBuilder>(() => WebApplication.CreateBuilder([])))
    { }

    /// <summary>
    /// Settings that the given builder finds.
    /// </summary>
    public AppSettings(IHostApplicationBuilder builder) : this(new Lazy<IHostApplicationBuilder>(builder))
    { }
}
