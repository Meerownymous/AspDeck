using Microsoft.AspNetCore.Builder;

namespace AspDeck.Feature;

/// <summary>
/// Feature that keeps an answered exception out of the log.
/// </summary>
// If the answer to an exception fails, the exception still ends up in the log.
public sealed class NoLogging() : FeatureEnvelope<ExceptionHandlerOptions>(
    new GivenLogging((_, _) => { })
);
