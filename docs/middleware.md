# Middleware

This page shows how to add middleware of ASP.NET. The [tea shop guide](tea-shop.md#our-own-ingredient-adds-what-is-missing) has a first example.

## Places

> **Ada:** As a user, I do not want another website to show my orders in a frame.\
> **Dev:** As a developer, I want one piece of code to act on many requests.

Middleware is such a piece: a step on the way of a request to its route.

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    new Routes(new Get("/orders", () => "Green tea")),
    new AsIngredient(
        // It runs ahead of the routes, wherever it stands in the list.
        Place.BeforeFiles,
        app => app.Use((context, next) =>
        {
            // The browser keeps this answer out of every frame.
            context.Response.Headers.XFrameOptions = "DENY";
            return next(context);
        })
    )
)
```

Middleware for the whole app picks one of three places, and a request passes them in this order:

| Place | What the middleware sees |
| --- | --- |
| `BeforeFiles` | every request that no earlier ingredient answers, before the app chooses its route |
| `BeforeLogin` | each request no file answers |
| `BeforeRoute` | each request that the [limit](production.md#limit-requests) and the login let through |

The ingredients that answer earlier are `Health`, [`Https`](production.md#https) and
[`AllowedOrigins`](frontend.md#call-the-app-from-another-website). `app.Use` comes from `Microsoft.AspNetCore.Builder`.

Two ingredients at one place run in
[no promised order](adr/0001-an-ingredient-names-its-place.md). `JoinedIngredient` keeps the order of those it is
given.

## Around some routes

> **Ada:** As a user, I want to hear that the shop takes no orders at night.\
> **Dev:** As a developer, I want a check for the orders that no other route runs.

A `MiddlewareRoute` runs a function for the routes inside. The function gets the request and `next`, as in `app.Use`:

```csharp
new Routes(
    new Get("/products", () => products),
    new MiddlewareRoute(
        (context, next) =>
            shop.IsOpen()
                // The request goes on to its route.
                ? next(context)
                // The function answers, and the route never runs.
                : Results.Text("We are closed.", statusCode: 503)
                    .ExecuteAsync(context),
        new OrderRoutes(orders)
    )
)
```

It takes one route, several, a `RouteGroup` or a class of our own, and works inside each of them too.

The answer is there once `next` is done, so a log entry can name its status. We give this part a name:

```csharp
public sealed class StatusLoggingRoutes(params IRoute[] routes) : RouteEnvelope(
    new MiddlewareRoute(
        async (context, next) =>
        {
            await next(context);
            context.RequestServices
                .GetRequiredService<ILogger<StatusLoggingRoutes>>()
                .LogInformation(
                    "The answer has the status {Status}.",
                    context.Response.StatusCode
                );
        },
        routes
    )
);
```

A login and a limit run first, also if they stand inside:

| Order | What the function sees |
| --- | --- |
| the [check for other websites](logins.md#requests-from-other-websites), each limit and each login | nothing of a request that gets 403, 429 or 401 there |
| the outer `MiddlewareRoute` | every other request to its routes |
| the inner one | what the outer one lets through |
| the route | |

| What to know | Why |
| --- | --- |
| the function runs even if the route refuses a value with 400 | the route reads its values after it |
| an unknown path, a 405 for another method and a 415 for a body without JSON do not reach it | ASP.NET finds no route inside for them |
| it runs around a route with a `ShortCircuit()` too, without a login, a limit or the check for other websites ahead of it | ASP.NET skips them there. In a `Closed` the route itself still answers 500 |
| an app does not start if a route inside hands its requests to another endpoint, as `MapFallbackToController` does | the function would not run there |
| the paths of an `OpenIdLogin`, such as `/login`, do not reach it | they stand outside [every block around a `Closed`](adr/0017-a-closed-takes-its-login.md) |
| if the route throws, so does `next` | [`OnError`](errors-and-logs.md) answers further out |
| the token of the request is `context.RequestAborted` | the function has no parameter `cancel` |

[ADR 0043](adr/0043-middleware-may-stand-around-routes.md) has the reasons.
