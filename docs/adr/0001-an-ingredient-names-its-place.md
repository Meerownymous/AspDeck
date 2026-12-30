# An ingredient says where it acts on a request

## Decision

Each ingredient of an app says at which place it acts on a request. AspDeck fixes the order of the places and sorts the
ingredients by it. The order in which you list them has no effect.

Two ingredients at the same place are independent of each other. If one needs the other to run first, you join both into
one ingredient, which fixes their order.

## Why

A wrong order could break an app without a hint. In 0.6.0 a valid login gets 401 if `BasicAuth` comes after `Routes`.
`ConsoleErrorLog` after `Routes` logs no error.

## Consequences

- Middleware for the [whole app](0043-middleware-may-stand-around-routes.md) picks one of three places. `BeforeFiles`
  sees every request that [`Https`](0024-a-request-over-http-goes-to-https.md) and
  [`AllowedOrigins`](0027-an-app-names-the-websites-that-may-call-it.md) let through. `BeforeLogin` sees the requests
  that no file answers. `BeforeRoute` knows the user, because `Login` checks access before it.
- The error handling is at `OnError` and covers everything after it.
  [Compression](0028-an-app-compresses-text-over-https.md), the [proxy](0025-an-app-names-its-proxy.md) and
  [`/health`](0026-a-hoster-asks-at-health.md) come next.
- Files come before [route and login](0022-a-file-goes-ahead-of-the-login.md), so they are open to everyone.
- Ingredients at the same place have no order. Only the [routes always go first](0054-an-app-builds-its-routes-last.md).
- The order does matter for ASP.NET log targets added by hand: [ADR 0014](0014-a-log-goes-to-named-targets.md).

## Rejected

- The order of the constructor for ingredients at the same place: the order would matter again.
- Every inner place for middleware of an app: each would be hard to change later.
- Relations such as "after authentication", sorted as a graph: you would only see a contradiction when the app starts.
