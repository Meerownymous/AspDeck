using Microsoft.Extensions.Logging;

namespace AspDeck.Feature;

/// <summary>
/// Target that writes a log to the console.
/// </summary>
public sealed class ConsoleTarget() : FeatureEnvelope<ILoggingBuilder>(
    (logging, _) => logging.AddConsole()
);
