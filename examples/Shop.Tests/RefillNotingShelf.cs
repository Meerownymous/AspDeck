using OneOf;

namespace Shop.Tests;

/// <summary>
/// Shelf that tells about each refill.
/// </summary>
public sealed class RefillNotingShelf(Action note, IShelf inner) : IShelf
{
    public IAsyncEnumerable<Product> Products() => inner.Products();

    public OneOf<Product, NoSuchProduct, RefusedCount> Take(int productId, int count) =>
        inner.Take(productId, count);

    public async Task Refill(CancellationToken cancel = default)
    {
        await inner.Refill(cancel);
        note();
    }

    public ShelfSize Size() => inner.Size();

    public OneOf<ShelfSize, RefusedSize> Resize(ShelfSize size) => inner.Resize(size);
}
