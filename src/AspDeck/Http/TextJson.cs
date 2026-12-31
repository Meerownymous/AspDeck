namespace AspDeck.Http;

/// <summary>
/// JSON that a request has inside another text, with the record that it stands for.
/// </summary>
public sealed record TextJson(string Json, Type Record);
