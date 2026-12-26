namespace AspDeck;

/// <summary>
/// Path of a value in a JSON, and why it is refused.
/// </summary>
public sealed record RefusedValue(string Path, string Reason);
