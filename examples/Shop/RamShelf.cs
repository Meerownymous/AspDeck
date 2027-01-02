using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using OneOf;

namespace Shop;

/// <summary>
/// Shelf in memory.
/// </summary>
public sealed class RamShelf(ShelfSize size, params Product[] products) : IShelf
{
    private readonly Lock gate = new();

    private readonly StrongBox<int> sizeInPieces = new(size.Pieces);

    private readonly ConcurrentDictionary<int, Product> productsById =
        new(products.Select(product => KeyValuePair.Create(product.Id, product)));

    public IAsyncEnumerable<Product> Products() =>
        productsById
            .Select(entry => entry.Value)
            .OrderBy(product => product.Id)
            .ToAsyncEnumerable();

    public OneOf<Product, NoSuchProduct, RefusedCount> Take(int productId, int count)
    {
        lock (gate)
            return
                productsById.TryGetValue(productId, out var product)
                    ? TakeFrom(product, count)
                    : new NoSuchProduct(productId);
    }

    public Task Refill(CancellationToken cancel = default)
    {
        lock (gate)
            foreach (var (id, product) in productsById)
                productsById[id] =
                    product with { Stock = Math.Max(product.Stock, sizeInPieces.Value) };
        return Task.CompletedTask;
    }

    public ShelfSize Size()
    {
        lock (gate)
            return new ShelfSize(sizeInPieces.Value);
    }

    public OneOf<ShelfSize, RefusedSize> Resize(ShelfSize size)
    {
        lock (gate)
            return
                size.Pieces < 0
                    ? new RefusedSize(size.Pieces)
                    : new ShelfSize(sizeInPieces.Value = size.Pieces);
    }

    private OneOf<Product, NoSuchProduct, RefusedCount> TakeFrom(Product product, int count) =>
        count < 1 || count > product.Stock
            ? new RefusedCount(count, product.Stock)
            : productsById[product.Id] = product with { Stock = product.Stock - count };
}
