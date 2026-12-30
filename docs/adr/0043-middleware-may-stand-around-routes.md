# Middleware can be put around routes

## Decision

An `Intercepted` runs a function for the routes inside it. The function has the same form as in `app.Use` of ASP.NET:

```csharp
new Intercepted(
    (context, next) =>
        shop.IsOpen()
            ? next(context)
            : Results.Text("We are closed.", statusCode: 503)
                .ExecuteAsync(context),
    new OrderRoutes(orders)
)
```

It also takes an `IEndpointFilter` of ASP.NET, which runs right around the function of a route:

```csharp
new Intercepted(new IdempotencyKeyRequiringFilter(), new OrderRoutes(orders))
```

If a route has two around it, the outer one runs first, but every function runs before every filter. The request check,
each limit and each login run before all of them, even if they are inside.

## Why

A check for the orders shouldn't run on every other route, and we don't want to repeat it in each function. A log entry
needs the status of the answer. Packages bring filters, and nobody wants to rewrite one.

## Consequences

- A function sees a request that the route refuses with 400. A filter [misses some](../middleware.md#a-ready-filter).
- At a route with `.Taking(…)`, a filter finds no body among its arguments.
- Neither runs for an unknown path, a 405, a 415 or the paths of a login.
- An app [does not start](0002-an-app-put-together-wrong-does-not-start.md) if a route inside passes its requests to
  another endpoint, or could skip a filter, as `MapControllers` could.
- With a `ShortCircuit()`, ASP.NET skips the request check, limits and logins. Middleware around a `Closed` then still
  runs and may answer. The route itself answers 500.
- The function has no form with [`cancel`](0032-a-call-takes-its-cancellation-token.md), because its `HttpContext` has
  the token.

## Rejected

- Only filters: a filter returns before the answer has its status.
- Our own interface: [one function](0036-an-interface-names-a-concept.md) is enough.
