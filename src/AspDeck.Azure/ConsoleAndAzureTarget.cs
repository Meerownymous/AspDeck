using AspDeck.Feature;
using Microsoft.Extensions.Logging;

namespace AspDeck.Azure;

/// <summary>
/// Target that writes a log to the console and to Azure App Service.
/// </summary>
public sealed class ConsoleAndAzureTarget() : FeatureEnvelope<ILoggingBuilder>(
    new JoinedFeature<ILoggingBuilder>(
        new ConsoleTarget(),
        new AppServiceTarget()
    )
);
