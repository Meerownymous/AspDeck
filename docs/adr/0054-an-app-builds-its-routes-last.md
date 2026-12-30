# An app builds its routes last

## Decision

At `Place.Routes`, the `RouteMap` of an app maps the routes first. Its `RouteCheck` builds and checks them last, after
every ingredient.

## Why

Say an app keeps a group of ASP.NET, and another ingredient calls `RequireAuthorization()` on it. If the route `/admin`
was built before that, it would stay open.

## Consequences

- A change by an ingredient at `Place.Routes` counts like one inside `Routes`. Their order doesn't matter.
- A `Closed` and an `Open` decide about a route while it is built. A route that joins their groups later gets their
  access. An `AllowAnonymous()` inside a `Closed` still stops the start.
- Outside a `Closed`, a late `AllowAnonymous()` opens a route in an `Open`, just like an early one.
- An ingredient at `Place.Routes` sees the endpoints of `Routes`, and each such look builds them again.
- If an `AsRoute` reads something while it maps, that has to be set at `Place.BeforeRoute` or earlier.
- If a route of another ingredient has the path of a login, the app doesn't start.
- Once the app starts, changing a group has no effect.
- If no ingredient looks, a route is [built once](0041-an-app-builds-each-route-once.md).

## Rejected

- A message when a change comes too late: ASP.NET doesn't report it, so only a second build would find it.
- A separate `Place` for the check: a change by an ingredient there would come too late again.
- Adding the routes to the app only at the end: an ingredient that checks all endpoints would miss them.
