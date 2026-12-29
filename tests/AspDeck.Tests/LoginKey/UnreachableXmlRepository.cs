using AspDeck.LoginKey;

namespace AspDeck.Tests.LoginKey;

/// <summary>
/// XML repository that throws at each call.
/// </summary>
public sealed class UnreachableXmlRepository() : XmlRepositoryEnvelope(
    () => throw new TimeoutException("The database of the keys is away."),
    (_, _) => throw new TimeoutException("The database of the keys is away.")
);
