using AspDeck.Host;
using AspDeck.Setting;
using AspDeck.Testing;
using Microsoft.AspNetCore.Builder;

namespace Shop.Tests;

/// <summary>
/// Tea shop in memory, with the customer ada and an admin.
/// </summary>
public sealed class ShopApp(IShelf shelf, IOrders orders) : HostEnvelope(
    () =>
        new TestedApp(
            () =>
                WebApplication.CreateBuilder(
                    new WebApplicationOptions { ApplicationName = "Shop", EnvironmentName = "Development" }
                ),
            new TeaShop(
                new GivenSettings(
                    ("Customer:ClientId", "ada"),
                    ("Customer:Secret", "example-only"),
                    ("Admin:ClientId", "admin"),
                    ("Admin:Secret", "example-only")
                ),
                shelf,
                orders
            )
        )
)
{
    /// <summary>
    /// Tea shop that keeps its orders in memory.
    /// </summary>
    public ShopApp(IShelf shelf) : this(
        shelf,
        new RamOrders(shelf, [], TimeProvider.System)
    )
    { }

    /// <summary>
    /// Tea shop with five pieces of green tea.
    /// </summary>
    public ShopApp() : this(
        new RamShelf(
            new ShelfSize(5),
            new Product(1, "Green tea", 4.50m, 5)
        )
    )
    { }
}
