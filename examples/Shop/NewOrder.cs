namespace Shop;

/// <summary>
/// Wish for some pieces of a product.
/// </summary>
public sealed record NewOrder(int ProductId, int Count);
