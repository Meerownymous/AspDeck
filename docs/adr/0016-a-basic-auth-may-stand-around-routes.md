# A Basic Auth can close only some of the routes

[ADR 0017](0017-a-closed-takes-its-login.md) replaces this decision.

## Decision

The place of a `BasicAuthLogin` shows what it closes. As an ingredient without routes, it closes the whole app. With
routes, it only closes those routes:

```csharp
new BasicAuthLogin(
    settings.Section("Login"),
    new Get("/orders", () => …)
)
```

If the whole app is closed too, such routes only let in the client of their own login.

## Why

You should see in the code which routes need a login. A shop with a public list of products would otherwise have to open
each of its pages.

A part such as `/admin` needs its own secret. Otherwise the client of the shop could get in there.

## Consequences

- If an app has no login for the whole app, each route outside a `BasicAuthLogin` is open. If you want a forgotten line
  to lock a route, you close the whole app, by [ADR 0004](0004-a-route-is-closed-until-it-is-opened.md).
- In such an app, an unknown path gets 404. In an app that is closed as a whole, it gets 401.
- ASP.NET ignores a `FallbackPolicy` of the app on the routes in a `BasicAuthLogin`.
- You cannot put a `BasicAuthLogin` into a `RouteGroup`. It takes the group instead.

## Rejected

- Both logins on such a route: a request has room for one client id and one secret.
- The client of the whole app gets in as well: a part such as `/admin` could not keep it out.
