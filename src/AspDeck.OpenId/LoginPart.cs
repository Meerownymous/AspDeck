namespace AspDeck.OpenId;

/// <summary>
/// Mark of a route that is a part of the login with the given scheme.
/// </summary>
public sealed record LoginPart(string Scheme, string AnswerName);
