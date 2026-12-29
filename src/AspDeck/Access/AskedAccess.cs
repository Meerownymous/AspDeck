namespace AspDeck.Access;

/// <summary>
/// Access of one group of routes, told apart from the same access of another group.
/// </summary>
public sealed class AskedAccess(IAccess inner) : AccessEnvelope(inner);
