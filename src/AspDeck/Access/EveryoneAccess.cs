namespace AspDeck.Access;

/// <summary>
/// Access for everyone, with or without a login.
/// </summary>
public sealed class EveryoneAccess() : AccessEnvelope(_ => true, () => false);
