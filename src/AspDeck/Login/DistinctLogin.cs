namespace AspDeck.Login;

/// <summary>
/// Login that equals no other one, even if both are made of the same login.
/// </summary>
public sealed class DistinctLogin(ILogin inner) : LoginEnvelope(inner);
