namespace Shop;

/// <summary>
/// Pieces of a product that a user bought.
/// </summary>
public sealed record Order(Guid Id, Guid UserId, string ProductName, int Count, decimal Total);
