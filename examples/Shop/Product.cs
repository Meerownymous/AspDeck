namespace Shop;

/// <summary>
/// Something to buy, with its price in euros.
/// </summary>
public sealed record Product(int Id, string Name, decimal Price, int Stock);
