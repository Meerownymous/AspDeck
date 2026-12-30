using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Hosting;

namespace AspDeck.Setting;

/// <summary>
/// Settings from environment variables, user secrets and the appsettings files, using the first one that has the value.
/// </summary>
// User secrets only count in development.
public sealed class AppSettings(Lazy<IHostApplicationBuilder> builder) : SettingsEnvelope(
    new ConfigurationSettings(
        () => builder.Value.Configuration,
        () => $"the environment {builder.Value.Environment.EnvironmentName}"
    )
)
{
    /// <summary>
    /// Settings of an app that doesn't have its own builder.
    /// </summary>
    public AppSettings() : this(new Lazy<IHostApplicationBuilder>(() => WebApplication.CreateBuilder([])))
    { }

    /// <summary>
    /// Settings of an app that uses the given builder.
    /// </summary>
    public AppSettings(IHostApplicationBuilder builder) : this(new Lazy<IHostApplicationBuilder>(builder))
    { }
}
