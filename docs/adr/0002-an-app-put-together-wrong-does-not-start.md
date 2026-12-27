# An app put together wrong does not start

## Decision

AspDeck checks an app before its first request. The app does not start in seven cases:

- An ingredient needs another one that is missing, such as a login for a route.
- Two ingredients serve a purpose that only one can serve, such as the error handling or the routes.
- A route has a function that ASP.NET cannot call, such as a `Get` that takes a record from a body.
- A route has a path that ASP.NET cannot read, such as `/orders/{id}/{id}`.
- A login or policy answers later.
- A route [takes a `User`](0006-a-route-takes-its-user-as-a-parameter.md) and is open for everyone.
- ASP.NET would open a route in a `Closed`, such as by an `[AllowAnonymous]`.

The exception names the ingredients at fault.

## Why

We want to see a mistake at the first start on our own machine. In 0.6.0 the second of two `Cycle` never runs, and
nothing tells us.

## Consequences

- An ingredient says what it needs, and whether an app may have several of its kind.
- `Routes` checks each path once its groups are complete, for a group may add a value or repeat one.
- An app has one `Routes`, and its parts are routes themselves.

## Rejected

- A standard ingredient in place of a missing one: AspDeck would have to guess how people log in.
- A start with 401 for each such route: the mistake shows only in use.
- The last of two ingredients wins: the order in the constructor would count again.
