# Middleware may stand around routes

## Decision

A `MiddlewareRoute` runs a function for the routes inside. The function has the form of `app.Use` in ASP.NET:

```csharp
new MiddlewareRoute(
    (context, next) =>
        shop.IsOpen()
            ? next(context)
            : Results.Text("We are closed.", statusCode: 503)
                .ExecuteAsync(context),
    new OrderRoutes(orders)
)
```

Of two around a route, the outer one runs first. The request check, each limit and each login stand ahead of both, also
if they stand inside.

## Why

We do not want a check for the orders to run on every other route, or to be repeated in each function. A log entry
needs the status of the answer.

## Consequences

- It sees a request that the route refuses with 400.
- An unknown path, a 405, a 415 and the paths of a login pass it by.
- An app [does not start](0002-an-app-put-together-wrong-does-not-start.md) if a route inside hands its requests to
  another endpoint.
- With a `ShortCircuit()` ASP.NET skips those checks. Middleware around a `Closed` then runs and may answer. The route
  itself answers 500.
- The function has no form with [`cancel`](0032-a-call-takes-its-cancellation-token.md), for its `HttpContext` brings
  the token along.

## Rejected

- An `IEndpointFilter` of ASP.NET: it returns before the answer has its status, and it misses a request with an unreadable
  body.
- An interface of our own: [one function](0036-an-interface-names-a-concept.md) does.
