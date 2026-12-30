# A route only names HTTP if its status is not 200

## Decision

Only the route knows HTTP. We take the first form that fits:

| Case | How the route answers |
| --- | --- |
| always 200 | a function returns the value: `Order` |
| another status | the route names a method and a [ready answer](0049-a-route-names-an-answer-for-each-outcome.md): `new NoContent204()` |
| several outcomes | the method returns a `OneOf`, and each outcome has a ready answer |
| an answer that AspDeck does not have, such as a redirect | a function returns a typed result: `RedirectHttpResult` |
| several such answers | a function returns `Results<PhysicalFileHttpResult, ContentHttpResult>` |
| an unexpected error | an exception, which `OnError` answers |

The typed results come from ASP.NET. A function names `Results<…>` once, before its parameters:

```csharp
new Get("/invoices/{id}",
    Results<PhysicalFileHttpResult, ContentHttpResult> (Guid id) =>
        invoices.Has(id)
            ? TypedResults.PhysicalFile(invoices.Path(id))
            : TypedResults.Text("No such invoice.", statusCode: 404)
)
```

## Why

Without a rule, a missing order may end as a 500, or each app finds its own way to a 404.

A client also needs to know each status, and it reads them in the [description](0030-an-app-describes-its-routes.md).

## Consequences

- `IOrders` and the use cases of an app stay free of HTTP. They say that an order is missing, and the route turns that
  into a 404.
- The typed results for a forbidden access, a redirect and a file have no status in the description.
- If a function returns a result that `Results<…>` does not list, the build fails.
- A `Results<…>` takes six results at most.
- An `async` function writes `Task<Results<…>>`.
- The README shows `Results.NotFound()` of ASP.NET, the simplest form for a first app. It returns an `IResult`, so the
  description names a 200.

## Rejected

- A helper, so we don't write `Results<…>` twice: the return type names it once, and C# converts each result to it.
- `Results<Ok<Order>, NotFound>` as the first choice: the function would repeat the outcomes that the method already
  names.
- An exception for a missing order: this outcome is expected, and the log would fill with errors.
