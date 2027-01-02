using AspDeck;
using AspDeck.Host;
using AspDeck.Setting;
using AspDeck.Testing;
using Microsoft.AspNetCore.Builder;

namespace Shop.Tests;

/// <summary>
/// Tea shop in memory, with the customer ada and an admin.
/// </summary>
public sealed class ShopApp(
    IShelf shelf,
    IOrders orders,
    IBacklog<Mail> mails,
    Func<Mail, CancellationToken, Task> send,
    TimeProvider clock
) : HostEnvelope(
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
                orders,
                mails,
                send,
                clock
            )
        )
)
{
    /// <summary>
    /// Tea shop that uses the given clock and has no emails to send.
    /// </summary>
    public ShopApp(IShelf shelf, TimeProvider clock) : this(
        shelf,
        new RamOrders(shelf, [], clock),
        new RamMailBacklog([], clock),
        (_, _) => Task.CompletedTask,
        clock
    )
    { }

    /// <summary>
    /// Tea shop that sends the given emails.
    /// </summary>
    public ShopApp(
        IBacklog<Mail> mails,
        Func<Mail, CancellationToken, Task> send,
        TimeProvider clock
    ) : this(
        new RamShelf(new ShelfSize(5)),
        new FailingOrders("This shop takes no orders."),
        mails,
        send,
        clock
    )
    { }

    /// <summary>
    /// Tea shop with the given orders and no emails to send.
    /// </summary>
    public ShopApp(IShelf shelf, IOrders orders) : this(
        shelf,
        orders,
        new RamMailBacklog([], TimeProvider.System),
        (_, _) => Task.CompletedTask,
        TimeProvider.System
    )
    { }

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
