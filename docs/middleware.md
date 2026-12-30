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

An `Intercepted` runs a function, or [a ready filter](#a-ready-filter), for the routes inside. The function gets the request and `next`, as in `app.Use`:

```csharp
new Routes(
    new Get("/products", () => products),
    new Intercepted(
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
    new Intercepted(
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
| the outer `Intercepted` | every other request to its routes |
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

### A ready filter

> **Ada:** As a user, I want to hear if my program sends an order without its key.\
> **Dev:** As a developer, I want to use the filter of a package as it is.

Packages for ASP.NET often bring an `IEndpointFilter`. An `Intercepted` takes one in place of the function. This small
one shows the form:

```csharp
public sealed class IdempotencyKeyRequiringFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext call,
        EndpointFilterDelegate next
    ) =>
        call.HttpContext.Request.Headers
            .ContainsKey("Idempotency-Key")
                // The call goes on to the route.
                ? await next(call)
                // The filter answers, and the route never runs.
                : TypedResults.BadRequest("The key is missing.");
}
```

```csharp
new Intercepted(
    new IdempotencyKeyRequiringFilter(),
    new Post("/orders", (NewOrder order) => orders.Add(order))
)
```

We make the filter with `new` and hand it what it needs. One object serves all requests, and the app does not dispose it.
`call.HttpContext.RequestServices` has the services of a request.

For code of our own a function is the better choice. It sees more requests, so a guard is a function or a
[`Closed`](logins.md). A filter fits if a package brings it, or if the code needs what the route returns.

| | Function | Filter |
| --- | --- | --- |
| the status of the answer | there once `next` is done | not there yet, unless the route writes its answer by itself |
| the result of the route | not visible | `next` gives it, and the filter may return another one. It is the value of a function, an `IResult` with `.Taking(…)`, and an `EmptyHttpResult` if the route writes by itself |
| what the route takes | not visible | `call.Arguments`, the parameters of the function in their order |
| a body that is no JSON, lacks a value or breaks a [rule](routes.md#rules-for-a-value) | the function runs | a route with a function answers 400 without the filter. With `.Taking(…)` the filter runs |
| no body at all, or a bad value in the path | the function runs | the filter runs. With a function in the route the status is 400 already |
| a route function that returns `null` as a `string` | 500 | 200 with `null` |
| `MapStaticAssets`, `MapRazorComponents` and `MapControllers` | the function runs | the app does not start, for the filter could be skipped |

ASP.NET keeps one filter for each action of a controller. If two blocks map the same controllers, one filter would take the
place of the other. The app also does not start if a route replaces its `RequestDelegate` with `Add`. It cannot see one that
does so with `Finally`: there the filter does not run.

> **Warning:** A filter that reads the order from `call.Arguments` does not find it at a route with `.Taking(…)`. There
> the only argument is the `HttpContext`, and the body is read after the filter. `call.GetArgument<NewOrder>(0)` ends in a
> 500, and a filter that looks for the order and finds none may let the request pass.

Of two filters the outer one runs first, as with two functions. Every function runs ahead of every filter, also if it
stands inside:

```csharp
// The function runs first, then the filter.
new Intercepted(
    new IdempotencyKeyRequiringFilter(),
    new Intercepted(
        (context, next) => next(context),
        new OrderRoutes(orders)
    )
)
```

[ADR 0043](adr/0043-middleware-may-stand-around-routes.md) has the reasons.
