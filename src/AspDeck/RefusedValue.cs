namespace AspDeck;

/// <summary>
/// Path of a value in a JSON document, and why the value is refused.
/// </summary>
public sealed record RefusedValue(string Path, string Reason);
