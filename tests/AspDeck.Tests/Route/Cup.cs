namespace AspDeck.Tests.Route;

/// <summary>
/// Cup of tea, with a note if its drinker has one.
/// </summary>
public sealed record Cup(string Tea, int Sugars, CupSize Size, string? Note = default);
