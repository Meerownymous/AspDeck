using System.Collections.Concurrent;
using AspDeck;
using AspDeck.Access;
using AspDeck.Ingredient;
using AspDeck.Login;
using AspDeck.OpenApi;
using AspDeck.Route;
using AspDeck.Setting;
using Shop;

var mailsByOrder = new ConcurrentDictionary<Guid, WaitingMail>();
var shelf =
    new RamShelf(
        new ShelfSize(10),
        new Product(1, "Green tea", 4.50m, 0),
        new Product(2, "Earl Grey", 3.90m, 0)
    );

await new WebApp(
    new Url("http://localhost:5002"),
    new TeaShop(
        new AppSettings(),
        shelf,
        new RamOrders(shelf, mailsByOrder, TimeProvider.System)
    ),
    new ShelfRefill(shelf.Refill, TimeProvider.System),
    new MailDelivery(
        new RamMailBacklog(mailsByOrder, TimeProvider.System),
        (mail, _) => Console.Out.WriteLineAsync($"Mail to {mail.To}: {mail.Text}"),
        TimeProvider.System
    )
).RunAsync();

/// <summary>
/// Page and routes of a tea shop, with their logins and protection.
/// </summary>
public sealed class TeaShop(ISettings settings, IShelf shelf, IOrders orders) : IngredientEnvelope(
    new JoinedIngredient(
        new StaticFiles(),
        new Routes(
            new Get("/products", shelf.Products()),
            new Closed(
                new JoinedLogin(
                    new BasicAuthLogin(
                        settings.Section("Customer")
                    ),
                    new BasicAuthLogin(
                        settings.Section("Admin")
                    )
                ),
                new UnstoredRoutes(
                    new OrderRoutes(orders),
                    new Open(
                        new RoleAccess("admin"),
                        new ShelfSizeRoutes(shelf)
                    )
                )
            )
        ),
        new Roles(user => user.Name == settings.Value("Admin:ClientId") ? ["admin"] : []),
        new OpenApiDescription()
            .WithClosed(),
        new Health(),
        new RequestLimit(
            100,
            TimeSpan.FromMinutes(1)
        ),
        new ResponseCompression(),
        new OnError(_ => Results.Text("Sorry, please try again.", statusCode: 500))
    )
);
