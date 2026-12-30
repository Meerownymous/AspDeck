# A route names HTTP only for another status than 200

## Decision

Only the route knows HTTP. The first form that fits is the one we take:

| Case | How the route answers |
| --- | --- |
| always 200 | a function returns the value: `Order` |
| another status | the route names a method and a [ready answer](0049-a-route-names-an-answer-for-each-outcome.md): `new NoContent204()` |
| several outcomes | the method returns a `OneOf`, and each outcome has a ready answer |
| an answer that AspDeck does not have, such as a redirect | a function returns a typed result: `RedirectHttpResult` |
| several of them | `Results<PhysicalFileHttpResult, ContentHttpResult>` |
| an unexpected error | an exception, which `OnError` answers |

The typed results are those of ASP.NET. A function names `Results<…>` once, ahead of its parameters:

```csharp
new Get("/invoices/{id}",
    Results<PhysicalFileHttpResult, ContentHttpResult> (Guid id) =>
        invoices.Has(id)
            ? TypedResults.PhysicalFile(invoices.Path(id))
            : TypedResults.Text("No such invoice.", statusCode: 404)
)
```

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
- The README shows `Results.NotFound()` of ASP.NET, the simplest form for a first app. It gives an `IResult`, and the
  description then names a 200.

## Rejected

- A helper that spares writing `Results<…>` twice: the return type of the function names it once, and C# converts each
  result to it.
- `Results<Ok<Order>, NotFound>` as the first choice: the function repeats the outcomes that the method names.
- An exception for a missing order: it is an expected outcome, and the log would fill with errors.
