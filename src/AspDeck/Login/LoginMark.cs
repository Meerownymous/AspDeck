namespace AspDeck.Login;

/// <summary>
/// Mark that names the login of an identity.
/// </summary>
// A cookie keeps the claims of a login, but it loses this mark.
public sealed record LoginMark(string Scheme);
