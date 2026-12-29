using AspDeck.Key;

namespace AspDeck.Tests.Key;

/// <summary>
/// Keys that throw at each call.
/// </summary>
public sealed class UnreachableKeys() : KeysEnvelope(
    () => throw new TimeoutException("The database of the keys is away."),
    (_, _) => throw new TimeoutException("The database of the keys is away.")
);
