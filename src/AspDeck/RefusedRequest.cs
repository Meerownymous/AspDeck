namespace AspDeck;

/// <summary>
/// Status of the answer to a request with a missing, unreadable or invalid value.
/// </summary>
public sealed record RefusedRequest(int Status);
