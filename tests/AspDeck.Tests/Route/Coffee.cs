namespace AspDeck.Tests.Route;

/// <summary>
/// Coffee with its count of shots.
/// </summary>
public sealed record Coffee(string Name, int Shots) : Drink(Name);
