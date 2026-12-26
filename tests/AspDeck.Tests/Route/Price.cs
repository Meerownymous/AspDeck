namespace AspDeck.Tests.Route;

/// <summary>
/// Price as a struct, with a tip if there is one.
/// </summary>
public readonly record struct Price(string Currency, decimal Amount, decimal Tip = 0);
