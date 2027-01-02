using OneOf;

namespace Shop;

/// <summary>
/// Shelf with products to sell.
/// </summary>
public interface IShelf
{
    /// <summary>
    /// All products, read again each time.
    /// </summary>
    IAsyncEnumerable<Product> Products();

    /// <summary>
    /// Takes pieces of a product, or says why it can't.
    /// </summary>
    OneOf<Product, NoSuchProduct, RefusedCount> Take(int productId, int count);

    /// <summary>
    /// Refills each product up to the size of the shelf.
    /// </summary>
    Task Refill(CancellationToken cancel = default);

    /// <summary>
    /// Size that the next refill uses.
    /// </summary>
    ShelfSize Size();

    /// <summary>
    /// Changes the size, or refuses one below zero.
    /// </summary>
    OneOf<ShelfSize, RefusedSize> Resize(ShelfSize size);
}
