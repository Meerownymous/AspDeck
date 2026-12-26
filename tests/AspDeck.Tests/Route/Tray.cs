namespace AspDeck.Tests.Route;

/// <summary>
/// Cups for one table.
/// </summary>
public sealed record Tray(string Table, Cup[] Cups, IReadOnlyDictionary<string, CupSize> Spares);
