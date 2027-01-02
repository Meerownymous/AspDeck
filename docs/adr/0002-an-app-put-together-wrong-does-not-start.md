# An app that is put together wrong does not start

## Decision

An app does not start in twelve cases:

- An ingredient needs another one that is missing, such as a login.
- Two ingredients do what only one can do, such as error handling.
- ASP.NET cannot call the function of a route, such as a `Get` with a record, or
  [an answer](0048-a-route-takes-its-answer-as-an-object.md) fails.
- A `Get` takes a [`JsonBody`](0049-a-route-names-an-answer-for-each-outcome.md).
- ASP.NET cannot read a path, such as `/orders/{id}/{id}`.
- A login or a policy isn't ready when the app starts.
- A `JoinedLogin` is empty.
- A route that is open to everyone [takes a `User`](0006-a-route-takes-its-user-as-a-parameter.md).
- A route answers the path of a login, [a `Health`](0026-a-hoster-asks-at-health.md) or
  [the description](0030-an-app-describes-its-routes.md).
- A file [answers the path of a route](0038-a-file-leaves-a-fixed-path-to-its-route.md).
- ASP.NET would open a route in a `Closed`, for example because of `[AllowAnonymous]`, or
  [skip](0043-middleware-may-stand-around-routes.md) an `Intercepted`.
- Something from this table is missing.

| Where | What is missing |
| --- | --- |
| `StaticFiles` | [the folder](0022-a-file-goes-ahead-of-the-login.md) |
| `FallbackPage` | [the page](0023-an-unknown-path-gets-the-page.md) |
| `.Except(…)`, `.Cached(…)` | the slash at the start of the path |
| `ReverseProxy` | [an address](0025-an-app-names-its-proxy.md) |
| `AllowedOrigins` | [an origin](0027-an-app-names-the-websites-that-may-call-it.md) |
| a limit | [a number](0029-a-caller-has-a-limit-of-requests.md) |
| `OpenIdLogin` | [one of its four routes](0019-an-app-writes-the-routes-of-a-login.md) |
| `Cycle` | [a pause](0031-a-cycle-runs-as-the-app-starts.md) |

The exception names the ingredients at fault.

## Why

An app that started anyway could hide the mistake. In 0.6.0 a second `Cycle` never runs.

## Consequences

- An ingredient says what it needs, and whether an app may have several.
- `RouteCheck` checks each path [after every ingredient](0054-an-app-builds-its-routes-last.md), and an app
  [builds each route once](0041-an-app-builds-each-route-once.md).
- An app has one `Routes`, made of routes.

## Rejected

- A default for a missing ingredient: AspDeck would guess the login.
- Such routes answer 401: you would only see the mistake when someone uses them.
- The last of two ingredients wins: the order would matter.
