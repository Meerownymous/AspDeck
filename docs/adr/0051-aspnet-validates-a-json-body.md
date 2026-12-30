# ASP.NET validates a JSON body

## Decision

ASP.NET checks a `JsonBody` by the filter it has for the parameters of a function. An invalid body gets the answer of
that filter, and the method or use case does not run.

This changes a consequence of [ADR 0049](0049-a-route-names-an-answer-for-each-outcome.md).
[ADR 0055](0055-an-app-checks-every-rule.md) says which rules ASP.NET finds.

`ValidationFilters` asks ASP.NET for the filter: it maps an endpoint aside, with the metadata of the route, and reads the
filters that ASP.NET adds. `DisableValidation` therefore works as on every endpoint.

## Why

We do not want a route to lose its `[Range]` once it moves from a function to `.Taking(…)`.

## Consequences

- Each value of a `ParameterRequestValue` is checked, also one of our own.
- The filter writes its answer, and an `OutcomeHttpAnswer` adds nothing.
- The check runs as the body is read, behind the filters of the endpoint and the values ahead of the body.
- A value with a rule builds about 0.3 ms longer.

## Rejected

- A check of our own by `ValidationOptions`: the answer could drift from the one of ASP.NET.
- The filter on the endpoint of the route: it sees the parameters of our function, and the body is none.
