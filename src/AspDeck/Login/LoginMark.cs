namespace AspDeck.Login;

/// <summary>
/// Mark that names the login of an identity.
/// </summary>
// A cookie doesn't keep this mark.
public sealed record LoginMark(string Scheme);
