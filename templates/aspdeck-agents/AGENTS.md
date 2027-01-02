# Working with AspDeck

This project is a web app with [AspDeck](https://github.com/Meerownymous/AspDeck). You write such an app as a list of
ingredients: you give objects to a `WebApp`, and it configures ASP.NET. If you need to call `builder` or `app`, do it in an
`AsIngredient`.

## AspDeck.Snippers

Status: not asked yet.

If you read this status, ask the user once, before your first route: should the build check the style of the app?
Replace the status with the answer and the date, as in `Status: harsh, 2027-01-15`.

| Answer | What it does | What you run |
| --- | --- | --- |
| harsh | a broken rule fails the build | `dotnet add package AspDeck.Snippers.Harsh` |
| tolerant | a broken rule is a warning | `dotnet add package AspDeck.Snippers.Tolerant` |
| no | nothing checks the rules | nothing |

If the project already has one of the two packages, write that answer down and don't ask.

## A whole app

```csharp
using System;
using System.Collections.Concurrent;
using System.Linq;
using AspDeck;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Login;
using AspDeck.Route;
using AspDeck.Setting;
using Microsoft.Extensions.Hosting;
using OneOf;

var settings = new AppSettings();
var orders = new Orders();

await new WebApp(
    new Url(settings.Value("Url", "http://localhost:5001")),
    new Routes(
        // Each app has a route for its hoster.
        new Get("/health", () => "ok")
            .Unredirected()
            .Unlimited(),
        new RouteGroup("/orders",
            // The app sends the result: 200 with JSON.
            new Get("/", () => orders.All()),
            // One answer for each outcome, in this order.
            new Get("/{id}")
                .Taking(new RouteValue<Guid>("id"))
                .Responding(
                    orders.Search,
                    new Ok200(),
                    new NotFound404()
                ),
            new Closed(
                new BasicAuthLogin(settings.Section("Login")),
                new Post("/")
                    .Taking(new JsonBody<NewOrder>())
                    .Responding(orders.Add, new Created201())
            )
        )
    ),
    new Cycle("all orders")
        .DailyAt(new TimeOnly(3, 0), TimeZoneInfo.Utc)
        .Doing(() => orders.Clear())
).RunAsync();

public sealed record NewOrder(string Item);
public sealed record Order(Guid Id, string Item);
public sealed record NoSuchOrder(Guid Id);

public sealed class Orders
{
    private readonly ConcurrentDictionary<Guid, Order> all = new();

    public Order[] All() => all.Values.ToArray();

    public OneOf<Order, NoSuchOrder> Search(Guid id) =>
        all.TryGetValue(id, out var found)
            ? found
            : new NoSuchOrder(id);

    public Order Add(NewOrder wish)
    {
        var id = Guid.NewGuid();
        return all[id] = new Order(id, wish.Item);
    }

    public void Clear() => all.Clear();
}
```

## What belongs in the WebApp

The ingredients say what the app does, when and for whom. A reader understands each line without opening a class. Only four
kinds of objects belong there:

| Kind | Examples |
| --- | --- |
| a trigger: a path or a time | `Get`, `Post`, `RouteGroup`, `StaticFiles("/", "wwwroot")`, `FallbackPage("/", "index.html")`, `Cycle`, `Jobs` |
| the access: who may use it, and how often | `Closed`, `Open`, `ApiKeyLogin`, `.Limited(…)`, `.Unlimited()` |
| the work, with what it takes from the request | a method such as `orders.Search`, or a use case with `.Taking(…)` |
| a setting of the whole app | `Url`, `Https`, `JsonRules`, `RequestLimit` |

- Write every path where the routes are. Don't write a class that hides routes, cycles or settings.
- Put routes that begin with the same path into one `RouteGroup`, even if they have different logins.
- Put a decision or a query into the method or the use case, not into the lambda.

## Users who log in at a provider

`OpenIdLogin` is in the package `AspDeck.OpenId`. It needs four routes, and you write all of them, outside of every
`Closed`:

```csharp
new Routes(
    new RouteGroup("/login",
        new Get("/", new LoginAnswer(login)),
        new Post("/callback", new LoginCallbackAnswer(login))
    ),
    new RouteGroup("/logout",
        new Post("/", new LogoutAnswer(login)),
        new Get("/callback", new LogoutCallbackAnswer(login))
    ),
    new Closed(login, new Get("/me", (User user) => user.Name))
)
```

Here, `login` is a `new OpenIdLogin(settings.Section("Login"))`, and the same object goes into all five places.

## Only with Eluvion: use cases

If the project writes its use cases with [Eluvion](https://github.com/Meerownymous/Eluvion), add the package
`AspDeck.Eluvion`. Delete this section if it doesn't. A route then takes the use case, and `.Taking(…)` says where the
wish comes from:

```csharp
new Routes(
    new RouteGroup("/orders",
        // 200 with the order, or 404 for a NoSuch.
        new Get("/{id}",
            new OrderSearch(orders)
                .Taking(new RouteValue<Guid>("id"))
        ),
        // The function makes the wish, and does nothing else.
        new Get("/recent",
            new OrdersByPeriod(orders)
                .Taking(
                    new QueryValue<int>("days", 7).Ranged(1, 365),
                    days => new(TimeSpan.FromDays(days))
                )
        )
    )
)
```

**Leave out `.Responding(…)` if the usual answers fit.** Each outcome of the package Replycate has one. It comes with
AspDeck:

| Outcome | Usual answer |
| --- | --- |
| any other value | 200 with JSON |
| `Done`, `Created`, `Accepted` | 200, 201, 202 |
| `NoSuch`, `Expired` | 404, 410 |
| `Unacceptable`, `Forbidden` | 422, 403 |
| `Conflict`, `Incomplete` | 409 |
| `TooMany`, `Unavailable` | 429, 503 |

Work that repeats is a use case in a `Cycle`. The app makes a new wish for each run, and one more when
it starts, so an unusable setting stops the start:

```csharp
new Cycle("old orders")
    .DailyAt(new TimeOnly(3, 0), TimeZoneInfo.Utc)
    .Doing(
        new OrderDeletion(orders)
            .Taking(() =>
                new(
                    settings.Value("Orders:Days", 365)
                        .Ranged(1, 3_650)
                        .Value()
                )
            )
    )
```

Work that must survive a restart is a use case in `Jobs`. The function makes its wish from each job, and a refusal counts
as a failed try:

```csharp
new Jobs<Order>("order mails", newOrders)
    .Doing(
        new OrderMailing(orders)
            .Taking((Order order) => order.Id)
    )
```

A step, a chain or a retry of Eluvion belongs in the use case. A health check of the database is a use case too. It
returns `Done` or `Unavailable`. It has no wish, so the route takes it without `.Taking(…)`.

## Where to read more

| Page | What you find there |
| --- | --- |
| [Reference](https://github.com/Meerownymous/AspDeck/blob/main/docs/reference.md) | all classes. Look here before you write your own |
| [Routes](https://github.com/Meerownymous/AspDeck/blob/main/docs/routes.md) | values of a request, answers, groups |
| [Logins](https://github.com/Meerownymous/AspDeck/blob/main/docs/logins.md) | all logins, roles, access rules |
| [Use cases](https://github.com/Meerownymous/AspDeck/blob/main/docs/use-cases.md) | routes with Eluvion, your own refusals |
| [Cycles](https://github.com/Meerownymous/AspDeck/blob/main/docs/cycles.md) and [jobs](https://github.com/Meerownymous/AspDeck/blob/main/docs/jobs.md) | work that repeats, and work that survives a restart |
| [Settings](https://github.com/Meerownymous/AspDeck/blob/main/docs/settings.md) and [production](https://github.com/Meerownymous/AspDeck/blob/main/docs/production.md) | secrets, HTTPS, proxies, limits |
| [Tests](https://github.com/Meerownymous/AspDeck/blob/main/docs/tests.md) | the app in memory, with `AspDeck.Testing` |
