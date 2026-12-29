using AspDeck.Access;

namespace AspDeck.Tests.Access;

/// <summary>
/// Access that needs no login and allows nobody.
/// </summary>
public sealed class RefusingAccess() : AccessEnvelope(_ => false, () => false);
