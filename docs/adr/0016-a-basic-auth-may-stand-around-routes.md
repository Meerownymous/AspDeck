# A Basic Auth may stand around routes

[ADR 0017](0017-a-closed-takes-its-login.md) replaces it.

## Decision

The place of a `BasicAuthLogin` shows what it closes. As an ingredient without routes it closes the whole app. With routes it
closes those routes alone:

```csharp
new BasicAuthLogin(
    settings.Section("Login"),
    new Get("/orders", () => …)
)
```

In an app that is closed as a whole, such routes let in the client of their own login alone.

## Why

We want to see in the code which routes need a login. A shop with an open list of products should not have to open each
of its pages.

We want a secret of its own for a part such as `/admin`, so the client of the shop does not get in there.

## Consequences

- An app without a login for the whole app leaves each route outside a `BasicAuthLogin` open. A developer who wants a
  forgotten line to lock a route closes the whole app, by [ADR 0004](0004-a-route-is-closed-until-it-is-opened.md).
- An unknown path gets 404 in such an app, and 401 in one that is closed as a whole.
- ASP.NET leaves out a `FallbackPolicy` of the app on such routes.
- A `BasicAuthLogin` does not go into a `RouteGroup`. It takes the group instead.

## Rejected

- Both logins on such a route: a request holds one client id and one secret.
- The client of the whole app as well: a part such as `/admin` could not shut it out.
