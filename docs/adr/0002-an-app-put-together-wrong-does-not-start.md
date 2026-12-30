# An app put together wrong does not start

## Decision

An app does not start in twelve cases:

- An ingredient lacks one it needs, such as a login.
- Two ingredients do what only one can, such as error handling.
- A route has a function that ASP.NET cannot call, such as `Get` with a record, or
  [an answer](0048-a-route-takes-its-answer-as-an-object.md) that fails.
- `Get` takes a [`JsonBody`](0049-a-route-names-an-answer-for-each-outcome.md).
- ASP.NET cannot read a path, like `/orders/{id}/{id}`.
- A login or policy answers later.
- A `JoinedLogin` is empty.
- A route open for everyone [takes a `User`](0006-a-route-takes-its-user-as-a-parameter.md).
- A route answers the path of a login, [a `Health`](0026-a-hoster-asks-at-health.md) or
  [the description](0030-an-app-describes-its-routes.md).
- A file [answers a route's path](0038-a-file-leaves-a-fixed-path-to-its-route.md).
- ASP.NET would open a route in a `Closed`, such as by `[AllowAnonymous]`, or
  [skip](0043-middleware-may-stand-around-routes.md) an `Intercepted`.
- `StaticFiles` [finds no folder](0022-a-file-goes-ahead-of-the-login.md), `FallbackPage`
  [no page](0023-an-unknown-path-gets-the-page.md), `.Except(…)` or `.Cached(…)` no slash,
  `ReverseProxy` [no address](0025-an-app-names-its-proxy.md),
  `AllowedOrigins` [no origin](0027-an-app-names-the-websites-that-may-call-it.md), a limit
  [no number](0029-a-caller-has-a-limit-of-requests.md), `Cycle` [no pause](0031-a-cycle-runs-as-the-app-starts.md).

The exception names the ingredients at fault.

## Why

We want to see mistakes at once. In 0.6.0 a second `Cycle` never runs.

## Consequences

- An ingredient says what it needs, and whether an app may have several.
- `RouteCheck` checks each path [after every ingredient](0054-an-app-builds-its-routes-last.md), and an app
  [builds each route once](0041-an-app-builds-each-route-once.md).
- An app has one `Routes`, made of routes.

## Rejected

- A standard ingredient for a missing one: AspDeck would guess the login.
- Such routes answer 401: the mistake shows only in use.
- The last of two ingredients wins: the order would count.
