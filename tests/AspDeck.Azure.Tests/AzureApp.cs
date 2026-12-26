using AspDeck.Host;
using AspDeck.Testing;

namespace AspDeck.Azure.Tests;

/// <summary>
/// Web app that runs as if in Azure App Service, with the given log settings.
/// </summary>
public sealed class AzureApp(string logSettingsJson, params IIngredient[] ingredients) : HostEnvelope(
    () =>
    {
        // Azure reads the variables once in a process, so every app shares one home.
        Environment.SetEnvironmentVariable(
            "HOME",
            new AppServiceHome()
                .Str()
        );
        Environment.SetEnvironmentVariable("WEBSITE_SITE_NAME", "aspdeck-tests");
        File.WriteAllText(
            Path.Combine(
                Directory.CreateDirectory(
                    Path.Combine(
                        new AppServiceHome()
                            .Str(),
                        "site",
                        "diagnostics"
                    )
                ).FullName,
                "settings.json"
            ),
            logSettingsJson
        );
        return new TestedApp(ingredients);
    }
);
