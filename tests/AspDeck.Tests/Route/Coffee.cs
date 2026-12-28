namespace AspDeck.Tests.Route;

/// <summary>
/// Coffee with its count of shots.
/// </summary>
// A route of an app may take a record that inherits.
#pragma warning disable STRICT1028
public sealed record Coffee(string Name, int Shots) : Drink(Name);
#pragma warning restore STRICT1028
