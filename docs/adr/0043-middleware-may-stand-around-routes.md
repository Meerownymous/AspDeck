# Middleware may stand around routes

## Decision

An `Intercepted` runs a function for the routes inside. The function has the form of `app.Use` in ASP.NET:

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

It also takes a ready `IEndpointFilter` of ASP.NET, which runs right around the function of a route:

```csharp
new Intercepted(new IdempotencyKeyRequiringFilter(), new OrderRoutes(orders))
```

Of two around a route, the outer one runs first, but each function runs ahead of each filter. The request check, each
limit and each login stand ahead of all, also if they stand inside.

## Why

We do not want a check for the orders to run on every other route, or to be repeated in each function. A log entry
needs the status of the answer. Packages bring filters, and nobody wants to rewrite one.

## Consequences

- A function sees a request that the route refuses with 400. A filter [misses some](../middleware.md#a-ready-filter).
- At a route with `.Taking(…)` a filter finds no body among its arguments.
- An unknown path, a 405, a 415 and the paths of a login pass both by.
- An app [does not start](0002-an-app-put-together-wrong-does-not-start.md) if a route inside hands its requests to
  another endpoint, or could skip a filter, such as `MapControllers`.
- With a `ShortCircuit()` ASP.NET skips those checks. Middleware around a `Closed` then runs and may answer. The route
  itself answers 500.
- The function has no form with [`cancel`](0032-a-call-takes-its-cancellation-token.md), for its `HttpContext` brings
  the token along.

## Rejected

- A filter alone: it returns before the answer has its status.
- An interface of our own: [one function](0036-an-interface-names-a-concept.md) does.
