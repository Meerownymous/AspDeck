# AspDeck

A web app for ASP.NET, composed of objects.

We list what an app has, and the list is the app. A setup file that grows with every feature becomes a few objects we
can read, name and use again.

```bash
dotnet add package AspDeck
```

This page describes the code of `main`. Version 0.6.0 on NuGet has older names, such as `ConsoleErrorLog` for
`ExceptionLog`.

## An app is the list of what it has

As a user, I want to open an address and get an answer. As a developer, I want to see at one glance what the app has.

```csharp
using AspDeck;
using AspDeck.Ingredient;
using AspDeck.Route;

await
    new WebApp(
        // The app listens on this address.
        new Url("http://localhost:5001"),
        new Routes(
            // GET /hello answers with a text.
            new Get("/hello", async context =>
            {
                await context.Response.WriteAsync("Hello!");
                return context.Response;
            })
        )
    ).RunAsync();
```

`Url` and `Routes` are ingredients: pieces an app is put together from.

## A route has the name of its HTTP method

As a user, I want to send an order. As a developer, I want to add a route in one place.

```csharp
new Routes(
    new Get("/orders", context => context.Response),
    // The answer to POST /orders has the status 201.
    new Post("/orders", context =>
    {
        context.Response.StatusCode = 201;
        return context.Response;
    })
)
```

`Put`, `Patch` and `Delete` work the same way.

## A login is one more ingredient

As a user, I want my orders closed to strangers. As a developer, I want to close a route where I write it.

```csharp
// ExceptionLog is in AspDeck.Log, BasicAuth in AspDeck.Auth.
new WebApp(
    // Failures of the routes below reach the log.
    new ExceptionLog(),
    // The login reads its id and secret from the settings.
    new BasicAuth(configuration),
    new Routes(
        // A request without a login gets 401.
        new Get(
            "/orders",
            context => context.Response,
            needsAuthentication: true
        )
    )
)
```

`BasicAuth` reads `Authentication:ClientId` and `Authentication:ClientSecret`. It stands ahead of `Routes`, and so does
`ExceptionLog`, for a request meets the ingredients in the order of the list.

## A cycle repeats work

As a user, I want old invitations to disappear. As a developer, I want that without a second program.

```csharp
new Cycle(
    "old invitations",
    () => invitations.RemoveOld(),
    // The app waits ten minutes after each run.
    pauseSeconds: 600
)
```

An app runs its first `Cycle` alone, and a second one stays still without an error.

## A part of an app becomes an ingredient

As a user, I want orders to work alike in every app. As a developer, I want to use a part of one app in the next one. We give the part a name:

```csharp
public sealed class OrderRoutes() : IngredientEnvelope(
    new Routes(
        new Get("/orders", context => context.Response),
        new Delete("/orders", context => context.Response)
    )
);
```

An app then lists `new OrderRoutes()`.

---

## Ingredients

| Ingredient | What it gives an app |
| --- | --- |
| `Url` | an address to listen on |
| `Routes` | routes, made of `Get`, `Post`, `Put`, `Patch` and `Delete` |
| `BasicAuth` | a login with a client id and a secret |
| `Logging` | a log set up by a function, or an `ILogger` as a service |
| `ExceptionLog` | a log of exceptions that requests throw |
| `Cycle` | work repeated after a fixed pause |
| `JoinedIngredient` | several ingredients as one |
| `AsIngredient` | an ingredient made of functions or pipes |

[GLOSSARY.md](GLOSSARY.md) explains the words, and [docs/adr](docs/adr) holds the decisions. Both describe the next version, 0.7.0.
