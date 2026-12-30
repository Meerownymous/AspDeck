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

- Each value of a `ParameterRequestValue` is checked, so an app writes a rule for its own values too.
- The filter writes its answer itself. An `OutcomeHttpAnswer` adds nothing to a response that has started.
- The check runs as the body is read. Filters of the endpoint run ahead of it, and so do the values ahead of the body.
- With `AddValidation`, a value takes about 0.3 ms longer to build as the app starts.
- ASP.NET finds a record by its `[ValidatableType]`, at a function of AspDeck too. A missing mark
  [stays unnoticed](../routes.md#rules-for-a-value).

## Rejected

- A check of our own by `ValidationOptions`: its methods are experimental in .NET 10, and the answer could drift from
  the one of ASP.NET.
- The filter on the endpoint of the route: it sees the parameters of our function, and the body is none.
