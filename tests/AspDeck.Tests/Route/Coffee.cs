namespace AspDeck.Tests.Route;

/// <summary>
/// Coffee with its number of shots.
/// </summary>
// A route of an app may take a record that inherits from another one.
#pragma warning disable SNIP1028_Inheritance
public sealed record Coffee(string Name, int Shots) : Drink(Name);
#pragma warning restore SNIP1028_Inheritance
