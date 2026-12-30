using AspDeck.Access;

namespace AspDeck.Tests.Access;

/// <summary>
/// Access that doesn't require a login but lets nobody in.
/// </summary>
public sealed class RefusingAccess() : AccessEnvelope(_ => false, () => false);
