using AspDeck.Setting;
using Microsoft.AspNetCore.Builder;

namespace AspDeck.Tests.Setting;

/// <summary>
/// Settings of an app with files and user secrets, in the given environment.
/// </summary>
public sealed class TestAppSettings(string environment) : SettingsEnvelope(
    new AppSettings(
        WebApplication.CreateBuilder(
            new WebApplicationOptions
            {
                ApplicationName = "AspDeck.Tests",
                EnvironmentName = environment,
                ContentRootPath = Path.Combine(AppContext.BaseDirectory, "Setting", "App")
            }
        )
    )
);
