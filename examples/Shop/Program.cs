using System.Collections.Concurrent;
using AspDeck;
using AspDeck.Access;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Login;
using AspDeck.OpenApi;
using AspDeck.Retry;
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
    new TeaShop(
        new AppSettings(),
        shelf,
        new RamOrders(shelf, mailsByOrder, TimeProvider.System),
        new RamMailBacklog(mailsByOrder, TimeProvider.System),
        (mail, _) => Console.Out.WriteLineAsync($"Mail to {mail.To}: {mail.Text}"),
        TimeProvider.System
    )
).RunAsync();

/// <summary>
/// Tea shop with a page, routes, logins, a refilled shelf and emails.
/// </summary>
public sealed class TeaShop(
    ISettings settings,
    IShelf shelf,
    IOrders orders,
    IBacklog<Mail> mails,
    Func<Mail, CancellationToken, Task> send,
    TimeProvider clock
) : IngredientEnvelope(
    new JoinedIngredient(
        new Url("http://localhost:5002"),
        new StaticFiles("/", "wwwroot"),
        new Routes(
            new Get("/health", () => "ok")
                .Unlimited(),
            new Get("/products", shelf.Products()),
            new Closed(
                new JoinedLogin(
                    new BasicAuthLogin(settings.Section("Customer")),
                    new BasicAuthLogin(settings.Section("Admin"))
                ),
                new UnstoredRoutes(
                    new RouteGroup("/orders",
                        new Get("/", (User user) => orders.Of(user)),
                        new Get("/{id}")
                            .Taking(new LoggedInUser(), new RouteValue<Guid>("id"))
                            .Responding(orders.Search, new Ok200(), new NotFound404()),
                        new Post("/")
                            .Taking(new LoggedInUser(), new JsonBody<NewOrder>())
                            .Responding(
                                orders.Add,
                                order => TypedResults.Created($"/orders/{order.Id}", order),
                                new NotFound404(),
                                new Unprocessable422()
                            )
                    ),
                    new Open(
                        new RoleAccess("admin"),
                        new RouteGroup("/settings/shelf",
                            new Get("/", () => shelf.Size()),
                            new Put("/")
                                .Taking(new JsonBody<ShelfSize>())
                                .Responding(shelf.Resize, new Ok200(), new Unprocessable422())
                        )
                    )
                )
            )
        ),
        new Cycle(
            "shelf refill",
            TimeSpan.FromMinutes(1),
            shelf.Refill,
            clock
        ),
        new Jobs<Mail>(
            "mails",
            mails,
            send,
            TimeSpan.FromSeconds(1),
            clock
        ).WithRetries(
            new GrowingPauses(
                TimeSpan.FromSeconds(5),
                4
            )
        ),
        new NamedRole(
            "admin",
            settings.Value("Admin:ClientId")
        ),
        new OpenApiDescription().WithClosed(),
        new RequestLimit(
            100,
            TimeSpan.FromMinutes(1)
        ),
        new ResponseCompression(),
        new OnError(_ => Results.Text("Sorry, please try again.", statusCode: 500))
    )
);
