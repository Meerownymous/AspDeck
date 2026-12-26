using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Hosting;

namespace AspDeck.Setting;

/// <summary>
/// Settings from environment variables, user secrets and the appsettings files, the first that has the value.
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
    /// Settings of an app without a builder of its own.
    /// </summary>
    public AppSettings() : this(new Lazy<IHostApplicationBuilder>(() => WebApplication.CreateBuilder([])))
    { }

    /// <summary>
    /// Settings of an app on the given builder.
    /// </summary>
    public AppSettings(IHostApplicationBuilder builder) : this(new Lazy<IHostApplicationBuilder>(builder))
    { }
}
