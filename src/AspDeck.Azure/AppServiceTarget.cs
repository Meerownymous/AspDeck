using AspDeck.Feature;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.AzureAppServices;

namespace AspDeck.Azure;

/// <summary>
/// Target that writes a log to the files and blobs of Azure App Service.
/// </summary>
// Outside Azure it writes nothing.
public sealed class AppServiceTarget() : FeatureEnvelope<ILoggingBuilder>(
    (logging, environment) =>
    {
        logging.AddAzureWebAppDiagnostics();
        if (logging.Services.Any(service => service.ImplementationType == typeof(FileLoggerProvider)))
            // Azure writes once a second and drops what waits as it is disposed.
            // The last provider added is the first one disposed, so Azure still writes while it waits.
            new ProviderTarget(
                () =>
                    new DisposeDelayingLoggerProvider(
                        TimeSpan.FromSeconds(2)
                    )
            ).Configure(logging, environment);
    }
);
