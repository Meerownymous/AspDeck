namespace AspDeck;

/// <summary>
/// Status of the answer to a request that lacks a value or has an unreadable one.
/// </summary>
public sealed record RefusedRequest(int Status);
