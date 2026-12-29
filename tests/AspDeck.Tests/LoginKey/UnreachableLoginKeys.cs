using AspDeck.LoginKey;

namespace AspDeck.Tests.LoginKey;

/// <summary>
/// Keys that throw at each call.
/// </summary>
public sealed class UnreachableLoginKeys() : LoginKeysEnvelope(
    () => throw new TimeoutException("The database of the keys is away."),
    (_, _) => throw new TimeoutException("The database of the keys is away.")
);
