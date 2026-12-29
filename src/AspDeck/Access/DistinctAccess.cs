namespace AspDeck.Access;

/// <summary>
/// Access that equals no other one, even if both are made of the same access.
/// </summary>
public sealed class DistinctAccess(IAccess inner) : AccessEnvelope(inner);
