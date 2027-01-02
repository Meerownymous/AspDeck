# AspDeck

AspDeck is a library for ASP.NET. This is what a web app looks like with it:

```csharp
await new WebApp(
    new Url("http://localhost:5001"),
    new Routes(
        new Get("/health", () => "ok"),
        new Closed(new BasicAuthLogin(settings),
            new RouteGroup("/todos",
                new Get("/", () => todoRepo.All()),
                new Get("/{id}", (Guid id) => todoRepo.Find(id)),
                new Post("/", (NewTodo wish) => todoRepo.Add(wish)),
                new Put("/{id}",
                    (Guid id, NewTodo wish) =>
                        todoRepo.Edit(id, wish)
                ),
                new Delete("/{id}", (Guid id) => todoRepo.Delete(id))
            )
        )
    )
).RunAsync();
```

You write a web app as a list of objects, and each object is one thing the app has. You see at a glance what the app can
do and which routes need a login. Each object also sets up the services it needs.

## Welcome

We're glad you want to give AspDeck a try. It can do quite a lot, from logins to health checks. Before we get there, we
start with something small: a tea shop that says hello.

### What You Will Learn

After reading this guide, you will be able to:

- Create an AspDeck project from scratch
- Define a route and return text or JSON from it
- Read JSON from a request
- Close a route with a login
- Run the app and talk to it with `curl`

### Guide Assumptions

This guide is for beginners who are new to AspDeck and ASP.NET. You have seen some C# before, and you know the basics of
HTTP: URLs, status codes and JSON.

If you know ASP.NET well, jump to [The Whole Shebang](#the-whole-shebang) and read the finished app first.

The commands are for a terminal on macOS or Linux.

### Getting Help If You're Stuck

We take this in small steps. If you get stuck at any of them, please
[open an issue](https://github.com/Meerownymous/AspDeck/issues) and tell us where.

The guide shows pieces of code as we add them. Sometimes it helps to see everything at once, and
[The Whole Shebang](#the-whole-shebang) has all of it.

### Where We Are Going

We start with an empty folder and end with a small shop. It shows its teas to everyone, takes orders and keeps those
orders behind a password.

We type everything by hand. That is a little more work, but we see how the pieces fit together.

## Before We Begin

AspDeck runs on .NET 10. Let's see what you have. Open a terminal and type:

```bash
$ dotnet --version
10.0.405
```

The first number has to be 10 or higher. If it is lower, or if the terminal does not know `dotnet`, get the SDK from the
[.NET download page](https://dotnet.microsoft.com/download).

OK, now that .NET is ready, let's move on to the AspDeck part.

## Starting From Scratch

We make a folder for our work and go into it:

```bash
mkdir tea
cd tea
```

Now we create our project and add AspDeck to it:

```bash
dotnet new web -n TeaShop
cd TeaShop
dotnet add package AspDeck
```

The first command makes a project called `TeaShop`, and the last one gets AspDeck from NuGet. We stay in the folder
`TeaShop` for the rest of this guide.

This guide needs version 0.7.0 or later, and the
[release notes](https://github.com/Meerownymous/AspDeck/releases/tag/0.7.0) show what has changed since 0.6.0. AspDeck has
not reached version 1.0, so names can still change.

## A Place to Put Things

C# sorts its classes into namespaces. To use a class, we first say which namespace it is in. We do this once for the
whole project, in a new file.

`Usings.cs`

```csharp
global using AspDeck;            // (1)
global using AspDeck.Access;     // (2)
global using AspDeck.Ingredient; // (3)
global using AspDeck.Login;      // (4)
global using AspDeck.Route;      // (5)
global using AspDeck.Setting;    // (6)
```

| | |
| --- | --- |
| (1) | The app itself, `WebApp` |
| (2) | Rules for who may use a route |
| (3) | The things an app can have, such as its address |
| (4) | Ways to log in |
| (5) | The routes, such as `Get` and `Post` |
| (6) | Settings, such as a password we keep out of the code |

The word `global` makes these names known in every file of the project. We are done with this file and never come back
to it in this guide.

## Generating a Response

We want an app that says hello. For that it has to do three things:

- Listen on an address for requests
- Find the code that belongs to a request
- Send back what this code returns

`dotnet new` already made a `Program.cs` for us. Delete what is in there and type this instead.

`Program.cs`

```csharp
var app =
    new WebApp(                                          // (1)
        new Url("http://localhost:5001"),                // (2)
        new Routes(                                      // (3)
            new Get("/greet", () => "Hello, tea lover!") // (4)
        )
    );

await app.RunAsync();                                    // (5)
```

| | |
| --- | --- |
| (1) | A `WebApp` is our app. In its parentheses we list what the app has. |
| (2) | The app listens on this address. |
| (3) | The app has routes. We start with a single one. |
| (4) | When a `GET` request comes in for `/greet`, this function runs. The app sends back what it returns. |
| (5) | The app starts here, and it runs until we stop it. |

That was the whole app. Let's look at it a bit closer, because everything else in AspDeck works the same way.

### Ingredients

`Url` and `Routes` are **ingredients**, our word for the things in the list of a `WebApp`. If the app
needs one more thing, we add one more ingredient, wherever we like in the list.

If you know ASP.NET, you may miss the `builder` and the calls that begin with `Use`. AspDeck makes them for us.

### Routes

A `Get` is a **route**. It joins a path with the function that answers it. The `() => …` is how C# writes a small
function without a name. The empty parentheses say that it takes nothing.

## Running It

Start the app:

```bash
dotnet run
```

The first start takes a while, because .NET has to build AspDeck too. This terminal now belongs to the app. Open a
second one and ask for the greeting:

```bash
$ curl http://localhost:5001/greet
Hello, tea lover!
```

It's alive! Pour yourself a cup of tea.

What about a path that we don't have? With `-i` we see the status code as well, and it is a `404 Not Found`:

```bash
curl -i http://localhost:5001/coffee
```

To stop the app, press Ctrl+C in the first terminal. From here on, stop it and start it again after each change.

## Sending Data

A greeting is nice, but a shop needs something to sell. We describe a tea in its own file.

`Product.cs`

```csharp
public sealed record Product(int Id, string Name, decimal Price);
```

A record is a short way to write a class that holds a few values. The `m` behind the prices below marks a `decimal`, the
C# type for money.

Now we put two teas at the top of `Program.cs`:

```csharp
Product[] products =
[
    new(1, "Green tea", 4.50m),
    new(2, "Earl Grey", 3.90m)
];
```

And we give the `Routes` two more routes. Mind the comma behind the first one.

```csharp
new Routes(
    new Get("/greet", () => "Hello, tea lover!"),
    new RouteGroup("/products",                       // (1)
        new Get("/", () => products),                 // (2)
        new Get("/{id}", (int id) =>                  // (3)
            products.Any(tea => tea.Id == id)
                ? Results.Ok(products.First(tea => tea.Id == id))
                : Results.NotFound()                  // (4)
        )
    )
)
```

| | |
| --- | --- |
| (1) | A `RouteGroup` puts `/products` in front of each path inside. |
| (2) | This route returns our own objects. The app turns them into JSON. |
| (3) | The `{id}` stands for any value. It goes into the parameter `id`, because they have the same name. |
| (4) | `Results` comes from ASP.NET. We use it when we want to choose the status code ourselves, here a 404. |

Restart the app and ask for the first tea:

```bash
$ curl http://localhost:5001/products/1
{"id":1,"name":"Green tea","price":4.50}
```

We never said how to write JSON. We returned a `Product`, and that was enough. Now ask for `/products/7`, and you get
the 404.

## Taking an Order

So far our visitors can only look. Now they send us something: which tea they want, and how many.

We need a place for the orders. This part is plain C# and has nothing to do with AspDeck.

`Orders.cs`

```csharp
using System.Collections.Concurrent;

public sealed record NewOrder(int ProductId, int Count);    // (1)

public sealed record Order(Guid Id, int ProductId, int Count);

public sealed class Orders
{
    private readonly ConcurrentQueue<Order> orders = new(); // (2)

    public Order Add(NewOrder order)
    {
        var added =
            new Order(Guid.NewGuid(), order.ProductId, order.Count);
        orders.Enqueue(added);
        return added;
    }

    public Order[] All() => orders.ToArray();
}
```

| | |
| --- | --- |
| (1) | A `NewOrder` is what the visitor sends. An `Order` also has an id, which we give it. |
| (2) | The orders are in memory, so they are gone after a restart. This kind of list is safe to use when two people order at the same time. |

In your own app, you would use a database for this. In `Program.cs` we create the `Orders` below the products:

```csharp
var orders = new Orders();
```

Then we add two routes at the end of the `Routes`:

```csharp
new RouteGroup("/orders",
    new Get("/", () => orders.All()),
    new Post("/", (NewOrder order) => orders.Add(order))
)
```

A `Post` answers `POST` requests. Its function takes a `NewOrder`, so the app reads the JSON of the request and makes a
`NewOrder` from it. Let's buy two green teas:

```bash
$ curl http://localhost:5001/orders \
    --json '{"productId": 1, "count": 2}'
{"id":"0b0e…","productId":1,"count":2}
```

Your id looks different, because each order gets a new one. (If your `curl` does not know `--json`, it is older than
version 7.82.)

And what if somebody forgets to say which tea?

```bash
$ curl http://localhost:5001/orders --json '{"count": 2}'
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": { "productId": ["The value is missing."] }
}
```

(`curl` prints this in one line.) Our function did not run, and we wrote no code for this check. If a value may be
missing, we give it a default in the record, such as `string? Note = null`.

## Closing a Route

There is a problem with our shop. Open http://localhost:5001/orders in a browser, and you see what everybody bought.

We want a password on the orders. The simplest way is **basic authentication**: the caller sends a name and a password
with each request. In `Program.cs`, we take the group with the order routes and put a `Closed` around it:

```csharp
new Closed(                                           // (1)
    new BasicAuthLogin(settings.Section("Login")),    // (2)
    new RouteGroup("/orders",
        new Get("/", () => orders.All()),
        new Post("/", (NewOrder order) => orders.Add(order))
    )
)
```

| | |
| --- | --- |
| (1) | A `Closed` is a route made of other routes. Nobody gets to them without a login. |
| (2) | This is the login. It reads the name and the password from the settings. |

The `settings` are one more line above the app:

```csharp
var settings = new AppSettings();
```

In plain ASP.NET, we mark each route that needs the login. If we forget the mark on one, the app still starts, and that
route is open. Here the login is around the routes, so the next one we add inside is closed too.

### Keeping the Password Out of the Code

A password in the code ends up in git, where many people can read it. .NET has a better place for it on our own machine,
the user secrets. They are in a file outside the project:

```bash
dotnet user-secrets init
dotnet user-secrets set "Login:ClientId" "anna"
dotnet user-secrets set "Login:Secret" "i-like-green-tea"
```

`settings.Section("Login")` means everything that begins with `Login:`. The login looks for `ClientId` and `Secret`
there. On a server we use the environment variables `Login__ClientId` and `Login__Secret`, or one of the
[other places](docs/settings.md) for settings.

What if we forget one of them? Then the app does not start, and it tells us why:

```
The setting "Login:Secret" is missing in the environment Development.
```

That way we find the mistake before a visitor does.

### Trying the Door

Restart the app. First we knock without a password, and then with one:

```bash
$ curl -i http://localhost:5001/orders
HTTP/1.1 401 Unauthorized

$ curl -u anna:i-like-green-tea http://localhost:5001/orders
[]
```

(We left out the other headers of the first answer.) The list is empty because we restarted the app. The teas are still
open for everyone.

When the app is online, we use this login only with HTTPS. It sends the password with every request, and without HTTPS
other people on the network can read it.

## The Whole Shebang

This may seem like a lot, because we used so many words. The code is short. Here is the complete `Program.cs`, in case
you hit a snag along the way:

```csharp
Product[] products =
[
    new(1, "Green tea", 4.50m),
    new(2, "Earl Grey", 3.90m)
];

var orders = new Orders();
var settings = new AppSettings();

var app =
    new WebApp(
        new Url("http://localhost:5001"),
        new Routes(
            new Get("/greet", () => "Hello, tea lover!"),
            new RouteGroup("/products",
                new Get("/", () => products),
                new Get("/{id}", (int id) =>
                    products.Any(tea => tea.Id == id)
                        ? Results.Ok(
                            products.First(tea => tea.Id == id)
                        )
                        : Results.NotFound()
                )
            ),
            new Closed(
                new BasicAuthLogin(settings.Section("Login")),
                new RouteGroup("/orders",
                    new Get("/", () => orders.All()),
                    new Post("/", (NewOrder order) => orders.Add(order))
                )
            )
        )
    );

await app.RunAsync();
```

The other three files haven't changed since we wrote them: [`Usings.cs`](#a-place-to-put-things),
[`Product.cs`](#sending-data) and [`Orders.cs`](#taking-an-order).

## The Path So Far

We covered a lot of ground. You have learned how to:

- Start an AspDeck project from scratch
- Put an app together from ingredients
- Return text, JSON and a status code from a route
- Read an order from a request
- Close routes with a login, and keep its password out of the code

You also got some protection that is [always on](docs/adr/0009-an-app-has-protection-built-in.md):

| What happens | What the app answers |
| --- | --- |
| our code throws an exception | a 500 without any details |
| a value is missing in the JSON of a request | a 400 with the name of the value, before our code runs |
| another website uses the login of a user to change something | a 403 |

## Where to Next?

The next guide is [The Tea Shop Grows](docs/tea-shop.md). It starts with the app we have now. We move the routes into
classes, let people log in with their own account and put the shop on a server.

If you are looking for something specific, one of these pages has it:

| Page | What you find there |
| --- | --- |
| [Routes](docs/routes.md) | `Put`, `Patch` and `Delete`, how to return a list or an object, status codes other than 200, a method with several outcomes, the JSON check, groups |
| [Use cases](docs/use-cases.md) | how to answer a request with a use case from the library Eluvion |
| [The example shop](docs/shop.md) | an app that uses many ingredients, with its [code](examples/Shop/Program.cs) |
| [A todo app](docs/todo-app.md) | an app with use cases, built route by route, with its [code](examples/Todos/Program.cs) |
| [Logins, users and roles](docs/logins.md) | all logins, several logins for the same routes, keys, your own access rules, CSRF |
| [Frontend](docs/frontend.md) | files, pages, CORS, OpenAPI |
| [Large files](docs/files.md) | uploads and downloads as a stream, a larger body, parts of a file |
| [Production](docs/production.md) | HTTPS, proxies, health checks, limits, compression |
| [Errors and logs](docs/errors-and-logs.md) | your own error answers, where the log goes, Azure, personal data |
| [Settings](docs/settings.md) | files, environment variables, user secrets |
| [Cycles](docs/cycles.md) | work that the app repeats, such as every minute or every Monday |
| [Jobs](docs/jobs.md) | work that survives a restart |
| [Tests](docs/tests.md) | how to test requests, users, jobs and turns |
| [Middleware](docs/middleware.md) | the places where your own code can run, and how to run code around some routes |
| [AspDeck.Snippers](src/AspDeck.Snippers/README.md) | a package that checks the style of your routes in the build |
| [AspDeck.Templates](templates/README.md) | a template that tells your coding agent how to write an app with AspDeck |
| [Reference](docs/reference.md) | tables with all classes |
| [Glossary](GLOSSARY.md) | the words we use |
| [Decisions](docs/adr) | why things are the way they are |
