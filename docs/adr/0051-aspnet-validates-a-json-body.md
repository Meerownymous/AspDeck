# ASP.NET validates a JSON body

## Decision

ASP.NET checks a `JsonBody` with the same filter that it uses for the parameters of a function. If the body is invalid,
that filter answers, and the method or use case does not run.

This changes a consequence of [ADR 0049](0049-a-route-names-an-answer-for-each-outcome.md).
[ADR 0055](0055-an-app-checks-every-rule.md) says which rules ASP.NET finds.

`ValidationFilters` gets the filter from ASP.NET. It maps a separate endpoint with the metadata of the route, and reads
the filters that ASP.NET adds to it. So `DisableValidation` works as it does on every endpoint.

## Why

Otherwise a route would lose its `[Range]` when you change it from a function to `.Taking(…)`.

## Consequences

- Each value of a `ParameterRequestValue` is checked, even if the app wrote it.
- The filter writes its answer, and an `OutcomeHttpAnswer` adds nothing to it.
- The check runs when the body is read. The filters of the endpoint and the values before the body come first.
- A value with a rule takes about 0.3 ms longer to build.

## Rejected

- Our own check with `ValidationOptions`: over time, its answer could differ from the one of ASP.NET.
- The filter on the endpoint of the route: it sees the parameters of our function, and the body isn't one of them.
