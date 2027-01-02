# A package answers requests with a use case

## Decision

With the package `AspDeck.Eluvion`, a use case of Eluvion answers a request:

```csharp
new Ordering(orders)
    .Taking(new JsonBody<NewOrder>())
    .Responding(new Created201(), new Unprocessable422())
```

`.Taking(…)` takes an `IRequestValue` of the wish, or one to five of them with a function, see
[ADR 0049](0049-a-route-names-an-answer-for-each-outcome.md). `.Responding(…)` takes one `ICaseAnswer` for each outcome,
from one to six. If you need a `Location`, a function answers the first outcome:

```csharp
.Responding(
    order => TypedResults.Created($"/orders/{order.Id}", order),
    new Unprocessable422()
)
```

A function for each outcome works too. Any other form does not compile.

This replaces the part of [ADR 0003](0003-an-app-joins-aspdeck-apia-and-eluvion.md) that postponed the package.
`AspDeck` still doesn't reference Eluvion.

## Why

If everything about HTTP is in the route, we can test a use case without a server. It also shouldn't have to know the
address of a new order, only because the route sends it as `Location`.

## Consequences

- An app with this package depends on Eluvion 0.4.0 or later. Other apps don't.
- For functions, the description lists each result whose class has a fixed status, such as `Created`. It leaves out a
  `TypedResults.Json` or a `Results.Ok`.
- A use case gets the [token](0032-a-call-takes-its-cancellation-token.md) of the request.
- A route leaves out `.Responding(…)` if each outcome has [a usual answer](0057-a-common-outcome-has-a-usual-answer.md).
- A route can name the method of a use case without the package:
  `.Responding(new Ordering(orders).Yield, new Created201(), new Unprocessable422())`.
- `TypedResults.Conflict` sends its outcome to the caller, and `new Conflict409()` keeps it in the app.

## Rejected

- An interface for a use case that takes a request: `.Taking(…)` already returns an `IHttpAnswer`.
- `.Responding(…)` on every `IRequestValue`: it would compile on a `JsonBody`.
