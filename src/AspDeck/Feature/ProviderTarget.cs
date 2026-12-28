using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AspDeck.Feature;

/// <summary>
/// Target that writes a log to a logger provider of .NET.
/// </summary>
public sealed class ProviderTarget(Func<ILoggerProvider> provider) : FeatureEnvelope<ILoggingBuilder>(
    (logging, _) => logging.Services.AddSingleton(_ => provider())
);
