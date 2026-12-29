using AspDeck.Http;

namespace AspDeck.Tests.Http;

/// <summary>
/// Given value, without a word to its endpoint.
/// </summary>
public sealed class UnconfiguredValue<T>(IRequestValue<T> inner) : RequestValueEnvelope<T>(
    inner.Value,
    _ => { }
);
