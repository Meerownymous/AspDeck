# A package answers with a use case

## Decision

The package `AspDeck.Eluvion` answers a request with a use case of Eluvion:

```csharp
new Ordering(orders)
    .Taking(new JsonBody<NewOrder>())
    .Responding(new Created201(), new Unprocessable422())
```

`.Taking(…)` takes an `IRequestValue` of the wish, or one to five with a function,
by [ADR 0049](0049-a-route-names-an-answer-for-each-outcome.md).
`.Responding(…)` takes one `ICaseAnswer` for each of one to six outcomes. For a `Location`, a
function answers the first:

```csharp
.Responding(
    order => TypedResults.Created($"/orders/{order.Id}", order),
    new Unprocessable422()
)
```

A function for each outcome works too. Any other form does not compile.

This replaces the part of [ADR 0003](0003-an-app-joins-aspdeck-apia-and-eluvion.md) that put the package off.
`AspDeck` still references no Eluvion.

## Why

We want everything about HTTP in the route, and use cases that run in a test without a server. We do not want a use case
to know the address of a new order only because the route sends it as `Location`.

## Consequences

- An app with this package depends on a version of Eluvion, 0.3.0 or later. An app without it does not.
- For functions, the description lists each result whose class has a fixed status, such as `Created`. It leaves out a
  `TypedResults.Json` or a `Results.Ok`, as for a `Results<…>`.
- A use case of Eluvion takes no `CancellationToken`, so it runs to its end after the caller leaves.
- A route can name the method of a use case without the package:
  `.Responding(new Ordering(orders).Yield, new Created201(), new Unprocessable422())`.
- `TypedResults.Conflict` sends its outcome, and `new Conflict409()` keeps it in the app.

## Rejected

- An interface for a use case that takes a request: the outcome of a use case is an `IRequestValue` already.
- `.Responding(…)` on every `IRequestValue`: it would compile on a `JsonBody`.
