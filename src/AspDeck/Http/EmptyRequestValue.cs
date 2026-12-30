namespace AspDeck.Http;

/// <summary>
/// Value that takes nothing from a request.
/// </summary>
public sealed class EmptyRequestValue() : RequestValueEnvelope<ValueTuple>(_ => ValueTuple.Create());
