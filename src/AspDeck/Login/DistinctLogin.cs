namespace AspDeck.Login;

/// <summary>
/// Login that never equals another one, even if both are made from the same login.
/// </summary>
public sealed class DistinctLogin(ILogin inner) : LoginEnvelope(inner);
