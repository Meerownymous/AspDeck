using AspDeck.Http;

namespace AspDeck.Tests.Http;

/// <summary>
/// Value that behaves like the given one but doesn't configure its endpoint.
/// </summary>
public sealed class UnconfiguredValue<T>(IRequestValue<T> inner) : RequestValueEnvelope<T>(
    inner.Value,
    _ => { }
);
