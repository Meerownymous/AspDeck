# ASP.NET validates a JSON body

## Decision

With `AddValidation` in the app, ASP.NET checks a `JsonBody` by the filter it has for the parameters of a function. An
invalid body gets the answer of that filter, and the method or use case does not run.

This changes a consequence of [ADR 0049](0049-a-route-names-an-answer-for-each-outcome.md).

`ValidationFilters` asks ASP.NET for the filter: it maps an endpoint aside, with the metadata of the route, and reads the
filters that ASP.NET adds. `DisableValidation` therefore works as on every endpoint.

## Why

We do not want a route to lose its `[Range]` once it moves from a function to `.Taking(…)`.

## Consequences

- Each value of a `ParameterRequestValue` is checked, also one of our own.
- The filter writes its answer, and an `OutcomeHttpAnswer` adds nothing.
- The check runs as the body is read, behind the filters of the endpoint and the values ahead of the body.
- With `AddValidation`, a value builds about 0.3 ms longer.
- ASP.NET finds a record by its `[ValidatableType]` alone. [`DECK2`](0011-an-app-brings-its-analyzer.md) warns of a
  missing mark.
- `DECK2` passes [what no mark changes](../routes.md#rules-for-a-value), a function in a variable or condition, and a `T`.
  It wrongly warns of a service, or a record known by a `MapPost` or dictionary.

## Rejected

- A check of our own by `ValidationOptions`: its methods are experimental in .NET 10, and the answer could drift from
  the one of ASP.NET.
- The filter on the endpoint of the route: it sees the parameters of our function, and the body is none.
