using Microsoft.AspNetCore.Builder;

namespace AspDeck.Feature;

/// <summary>
/// Feature that keeps an answered exception out of the log.
/// </summary>
// If the answer fails, the exception is logged anyway.
public sealed class NoLogging() : FeatureEnvelope<ExceptionHandlerOptions>(new GivenLogging((_, _) => { }));
