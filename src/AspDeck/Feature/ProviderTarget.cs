using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AspDeck.Feature;

/// <summary>
/// Target that writes a log to a logger provider of .NET.
/// </summary>
// The app disposes the provider as it ends.
public sealed class ProviderTarget(Func<ILoggerProvider> provider) : FeatureEnvelope<ILoggingBuilder>(
    // The services dispose what a function of theirs made, and leave a finished object alone.
    (logging, _) => logging.Services.AddSingleton(_ => provider())
);
