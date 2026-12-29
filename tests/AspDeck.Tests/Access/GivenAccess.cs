using AspDeck.Access;

namespace AspDeck.Tests.Access;

/// <summary>
/// Access that behaves as the given one.
/// </summary>
public sealed class GivenAccess(IAccess inner) : AccessEnvelope(inner);
