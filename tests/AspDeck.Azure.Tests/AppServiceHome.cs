using Tonga.Text;

namespace AspDeck.Azure.Tests;

/// <summary>
/// Path of a local home folder for Azure App Service.
/// </summary>
public sealed class AppServiceHome() : TextEnvelope(
    new AsText(() => Path.Combine(AppContext.BaseDirectory, "AppServiceHome"))
);
