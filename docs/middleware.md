# Middleware

This page shows how to add ASP.NET middleware.
The [tea shop guide](tea-shop.md#our-own-ingredient-adds-what-is-missing) has a first example.

## Places

> **Ada:** As a user, I don't want another website to show my orders in a frame.\
> **Dev:** As a developer, I want to write code once that runs for many requests.

That is what middleware does: it's a step that a request goes through on the way to its route.

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    new Routes(new Get("/orders", () => "Green tea")),
    new AsIngredient(
        // It runs before the routes, wherever you put it in the list.
        Place.BeforeFiles,
        app => app.Use((context, next) =>
        {
            // The browser won't show this answer in a frame.
            context.Response.Headers.XFrameOptions = "DENY";
            return next(context);
        })
    )
)
```

Middleware for the whole app runs at one of three places. A request goes through them in this order:

| Place | What the middleware sees |
| --- | --- |
| `BeforeFiles` | every request that no earlier ingredient has answered, before the app chooses the route |
| `BeforeLogin` | every request that isn't answered with a file |
| `BeforeRoute` | every request that gets past the [limit](production.md#limit-requests) and the login |

The ingredients that answer earlier are [`Https`](production.md#https) and
[`AllowedOrigins`](frontend.md#call-the-app-from-another-website). `app.Use` comes from `Microsoft.AspNetCore.Builder`.

If two ingredients act at the same place, AspDeck
[doesn't promise which one runs first](adr/0001-an-ingredient-names-its-place.md). If the order matters, put them into a
`JoinedIngredient`. It keeps their order.

## Middleware around some routes

> **Ada:** As a user, I want to be told that the shop takes no orders at night.\
> **Dev:** As a developer, I want a check that only runs for the order routes.

An `Intercepted` runs a function, or [a ready filter](#a-ready-filter), for the routes inside it. The function gets the
request and `next`, as in `app.Use`:

```csharp
new Routes(
    new Get("/products", () => products),
    new Intercepted(
        (context, next) =>
            shop.IsOpen()
                // The request goes on to its route.
                ? next(context)
                // The function answers, and the route doesn't run.
                : Results.Text("We are closed.", statusCode: 503)
                    .ExecuteAsync(context),
        new RouteGroup("/orders",
            new Get("/", () => orders.All()),
            new Post("/", (NewOrder order) => orders.Add(order))
        )
    )
)
```

You can put one route into it, several routes or a `RouteGroup`, and you can put it into a group.

When `next` is done, the answer is there. So you can write its status to the log, for example. Let's give this
function a name. Its class takes the routes from outside, so the app still shows them:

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

The login and the limit always run first, even if you put them inside the `Intercepted`:

| Order | What the function sees |
| --- | --- |
| the [check for other websites](logins.md#requests-from-other-websites), each limit and each login | It doesn't see requests that are refused here with 403, 429 or 401. |
| the outer `Intercepted` | It sees every other request to its routes. |
| the inner one | It sees what the outer one lets through. |
| the route | |

| What to know | Why |
| --- | --- |
| The function runs even if the route refuses a value with 400. | The route only reads its values after the function has run. |
| The function doesn't run for an unknown path, a 405 for another method or a 415 for a body without JSON. | ASP.NET finds no route inside the `Intercepted` for these requests. |
| The function also runs around a route with a `ShortCircuit()`. There, no login, limit or check for other websites runs before it. | ASP.NET skips them for such a route. In a `Closed`, the route itself still answers 500. |
| If a route inside passes its requests on to another endpoint, as `MapFallbackToController` does, the app doesn't start. | The function would not run for that endpoint. |
| The function doesn't run for the callbacks of an `OpenIdLogin`, such as `/login/callback`. | The login answers them before any route runs. |
| If the route throws, `next` throws too. | [`OnError`](errors-and-logs.md) only answers after the exception has left your function. |
| You find the cancellation token of the request in `context.RequestAborted`. | The function has no `cancel` parameter. |

### A ready filter

> **Ada:** As a user, I want to be told if my program sends an order without its key.\
> **Dev:** As a developer, I want to use a filter from a package as it is.

Packages for ASP.NET often come with an `IEndpointFilter`. You can give it to an `Intercepted` in place of the function.
Here is a small one, so you can see what a filter looks like:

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
                // The filter answers, and the route doesn't run.
                : TypedResults.BadRequest("The key is missing.");
}
```

```csharp
new Intercepted(
    new IdempotencyKeyRequiringFilter(),
    new Post("/orders", (NewOrder order) => orders.Add(order))
)
```

You create the filter with `new` and pass it what it needs. The app uses this one object for all requests and doesn't
dispose it. If the filter needs the services of a request, it finds them in `call.HttpContext.RequestServices`.

If you write the code yourself, a function is the better choice. It sees more requests, so always use a function or a
[`Closed`](logins.md) to protect your routes. Use a filter if it comes from a package, or if your code needs what the route
returns.

| | Function | Filter |
| --- | --- | --- |
| the status of the answer | You can read it when `next` is done. | It isn't there yet, unless the route writes its answer itself. |
| the result of the route | You can't see it. | `next` returns it, and the filter can return another one. It is the value your function returns, or an `IResult` with `.Taking(…)`. If the route writes its answer itself, it is an `EmptyHttpResult`. |
| what the route takes | You can't see it. | `call.Arguments` has the parameters of the route function, in their order. |
| a body that isn't JSON, lacks a value or breaks a [rule](routes.md#rules-for-a-value) | The function runs. | If the route has a function, it answers 400 and the filter doesn't run. With `.Taking(…)`, the filter runs. |
| no body at all, or a bad value in the path | The function runs. | The filter runs. If the route has a function, the status is already 400. |
| a route function that returns `null` as a `string` | The client gets a 500. | The client gets a 200 with `null`. |
| `MapStaticAssets`, `MapRazorComponents` and `MapControllers` | The function runs. | The app doesn't start, because requests could skip the filter. |

ASP.NET keeps one filter for each action of a controller. If two blocks map the same controllers, one filter would replace
the other. The app also doesn't start if a route replaces its `RequestDelegate` with `Add`. If a route does this with
`Finally`, the app can't detect it: it starts, and the filter doesn't run.

> **Warning:** If a filter reads the order from `call.Arguments`, it won't find it in a route with `.Taking(…)`. There, the
> only argument is the `HttpContext`, and the app reads the body after the filter. `call.GetArgument<NewOrder>(0)` leads to
> a 500. A filter that looks for the order and doesn't find one might let the request through.

If you use two filters, the outer one runs first, and it's the same with two functions. But every function runs before every
filter, even if the function is inside:

```csharp
// The function runs first, then the filter.
new Intercepted(
    new IdempotencyKeyRequiringFilter(),
    new Intercepted(
        (context, next) => next(context),
        new Post("/orders", (NewOrder order) => orders.Add(order))
    )
)
```

[ADR 0043](adr/0043-middleware-may-stand-around-routes.md) explains the reasons.
