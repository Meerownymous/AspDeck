using AspDeck.Feature;
using Microsoft.Extensions.Logging;

namespace AspDeck.Tests.Feature;

/// <summary>
/// Target made of a function.
/// </summary>
public sealed class GivenTarget(Action<ILoggingBuilder> configure) : FeatureEnvelope<ILoggingBuilder>(
    (logging, _) => configure(logging)
);
