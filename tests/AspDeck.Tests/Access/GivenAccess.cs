using AspDeck.Access;

namespace AspDeck.Tests.Access;

/// <summary>
/// Access that behaves like the given one.
/// </summary>
public sealed class GivenAccess(IAccess inner) : AccessEnvelope(inner);
