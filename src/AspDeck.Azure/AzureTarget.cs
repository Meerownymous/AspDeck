using AspDeck.Feature;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.AzureAppServices;

namespace AspDeck.Azure;

/// <summary>
/// Target that writes a log to the files and blobs of Azure App Service.
/// </summary>
// Outside Azure it writes nothing.
public sealed class AzureTarget() : FeatureEnvelope<ILoggingBuilder>(
    (logging, environment) =>
    {
        logging.AddAzureWebAppDiagnostics();
        if (logging.Services.Any(service => service.ImplementationType == typeof(FileLoggerProvider)))
            DelayDisposeOfAzure(logging, environment);
    }
)
{
    private static void DelayDisposeOfAzure(ILoggingBuilder logging, IHostEnvironment environment) =>
        new ProviderTarget(
            () =>
                new DisposeDelayingLoggerProvider(
                    LongerThanWriteInterval()
                )
        ).Configure(logging, environment);

    private static TimeSpan LongerThanWriteInterval() => TimeSpan.FromSeconds(2);
}
