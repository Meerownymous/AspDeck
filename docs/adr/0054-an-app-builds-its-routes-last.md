# An app builds its routes last

## Decision

At `Place.Routes`, an app maps the routes first, by its `RouteMap`. Its `RouteCheck` builds and checks them last, after
every ingredient.

## Why

An app keeps a group of ASP.NET, and another ingredient calls `RequireAuthorization()` on it. We do not want `/admin` to
stay open because its route was built before.

## Consequences

- A change by an ingredient at `Place.Routes` counts as one inside `Routes`, in any order of the two.
- A `Closed` and an `Open` decide as a route is built. A further route in their groups gets their access, and an
  `AllowAnonymous()` inside a `Closed` still stops the start.
- Outside a `Closed`, a late `AllowAnonymous()` opens a route in an `Open`, as an early one does.
- An ingredient there sees the endpoints of `Routes`, and each such look builds them anew.
- What an `AsRoute` reads as it maps is set at `Place.BeforeRoute` or earlier.
- A route of another ingredient at the path of a login stops the start.
- A change of a group has no effect once the app starts.
- Without such a look, a route is [built once](0041-an-app-builds-each-route-once.md).

## Rejected

- A message at a late change: ASP.NET reports none, so only a second build finds it.
- A `Place` of its own for the check: a change by an ingredient there would come too late again.
- Routes that join the app only at the end: an ingredient that checks all endpoints would miss them.
