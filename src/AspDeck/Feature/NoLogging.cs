using Microsoft.AspNetCore.Builder;

namespace AspDeck.Feature;

/// <summary>
/// Feature that keeps an answered exception out of the log.
/// </summary>
// An exception still reaches the log if its answer fails.
public sealed class NoLogging() : FeatureEnvelope<ExceptionHandlerOptions>(
    new GivenLogging((_, _) => { })
);
