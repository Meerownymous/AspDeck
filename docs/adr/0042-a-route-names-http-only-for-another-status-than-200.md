# A route names HTTP only for another status than 200

## Decision

What a route returns says how it answers. Only the route knows HTTP:

| Case | What the route returns |
| --- | --- |
| always 200 | the value: `Order` |
| always one other status | a typed result: `Created<Order>`, `NoContent` |
| several outcomes | `Results<Ok<Order>, NotFound>` |
| an unexpected error | an exception, which `OnError` answers |

The typed results are those of ASP.NET. The function names `Results<…>` once, ahead of its parameters:

```csharp
new Get("/orders/{id}", Results<Ok<Order>, NotFound> (Guid id) =>
    orders.WithId(id) is [var order]
        ? TypedResults.Ok(order)
        : TypedResults.NotFound()
)
```

A function has no helper for it. A method that returns a `OneOf` has one, by
[ADR 0049](0049-a-route-names-an-answer-for-each-outcome.md).

## Why

We do not want a missing order to end as a 500, nor each app to find its own way to a 404.

We want the [description](0030-an-app-describes-its-routes.md) to tell a client each status.

## Consequences

- `IOrders` and the use cases of an app stay free of HTTP. They say that an order is missing, and the route makes a 404
  of it.
- A forbidden access, a redirect and a file are typed results without a status in the description.
- A result that `Results<…>` does not list fails the build.
- A `Results<…>` takes six results at most.
- An `async` function writes `Task<Results<…>>`.

## Rejected

- A helper that spares writing `Results<…>` twice: the return type of the function names it once, and C# converts each
  result to it.
- `Results.NotFound()` of ASP.NET: it gives an `IResult`, and the description then names a 200.
- An exception for a missing order: it is an expected outcome, and the log would fill with errors.
