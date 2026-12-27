# An app put together wrong does not start

## Decision

AspDeck checks the ingredients of an app before it takes the first request. The app does not start in five cases:

- An ingredient needs another one that is missing, such as a login for a route.
- Two ingredients serve a purpose that only one can serve, such as the error handling.
- A route has a function that ASP.NET cannot call, such as a `Get` that takes a record from a body.
- A route has a path that ASP.NET cannot read, such as `/orders/{id}/{id}`.
- A login or policy answers later.

The exception names the ingredients at fault. Ingredients that add to each other work together, such as routes, workers,
logins and URLs.

## Why

We want to see a mistake at the first start on our own machine. In 0.6.0 the second of two `Cycle` never runs, and
nothing tells us.

## Consequences

- An ingredient says what it needs, and whether an app may have several of its kind.
- `Routes` checks each path once its groups are complete, for a group may add a `[FromRoute]` value or repeat one.
- An app may spread its routes over several `Routes`, such as one for each entity.

## Rejected

- A standard ingredient in place of a missing one: AspDeck would have to guess how people log in.
- A start with 401 for each such route: the mistake shows only in use.
- The last of two ingredients wins: the order in the constructor would count again.
