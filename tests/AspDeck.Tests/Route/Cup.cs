namespace AspDeck.Tests.Route;

/// <summary>
/// Cup of tea, with a note if its drinker has one.
/// </summary>
// An app may take a record with a ?.
#pragma warning disable STRICT1026
public sealed record Cup(string Tea, int Sugars, CupSize Size, string? Note = default);
#pragma warning restore STRICT1026
