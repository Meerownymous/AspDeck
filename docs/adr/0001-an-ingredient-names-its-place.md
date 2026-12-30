# An ingredient names its place

## Decision

Each ingredient of an app names the place where it acts on a request. AspDeck fixes the order of the places and sorts the
ingredients by it. The order in which a developer hands ingredients to the app has no meaning.

Two ingredients at one place are independent of each other. If one needs the other to run first, the developer joins both
into one ingredient, which fixes their order.

## Why

We want an app to work in whatever order we put its ingredients together. In 0.6.0 a valid login gets 401 if `BasicAuth`
comes behind `Routes`. `ConsoleErrorLog` behind `Routes` logs no error. Neither gives a hint.

## Consequences

- Middleware of the [whole app](0043-middleware-may-stand-around-routes.md) picks one of three places:
  `BeforeFiles` sees every request that [`Https`](0024-a-request-over-http-goes-to-https.md) and
  [`AllowedOrigins`](0027-an-app-names-the-websites-that-may-call-it.md) let through, `BeforeLogin` those no file answers.
  `BeforeRoute` knows the user, for `Login` checks access.
- The error handling stands around all, at `OnError`. [Compression](0028-an-app-compresses-text-over-https.md), the
  [proxy](0025-an-app-names-its-proxy.md) and [`/health`](0026-a-hoster-asks-at-health.md) follow.
- Files are open to all, ahead of [route and login](0022-a-file-goes-ahead-of-the-login.md).
- Ingredients at one place have no order. [Routes go first](0054-an-app-builds-its-routes-last.md).
- The order counts for ASP.NET targets added by hand: [ADR 0014](0014-a-log-goes-to-named-targets.md).

## Rejected

- The order of the constructor for ingredients at one place: it brings back the order we want to be free of.
- Every inner place for middleware of an app: each one would be hard to change later.
- Relations such as "after authentication", sorted as a graph: a contradiction shows only once the app starts.
