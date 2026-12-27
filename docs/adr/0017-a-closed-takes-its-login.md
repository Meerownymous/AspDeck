# A Closed takes its login

It replaces [ADR 0016](0016-a-basic-auth-may-stand-around-routes.md).

## Decision

`Closed` says what is closed, and the `ILogin` it takes says how a caller gets in. An `Open` inside decides by itself who
may use its routes:

```csharp
new Closed(
    new BasicAuth(settings.Section("Login")),
    new Get("/orders", () => …),
    new Open(
        new EveryoneAccess(),
        new Get("/orders/help", () => …)
    )
)
```

Without routes a `Closed` closes the whole app. With routes it lets in callers of its own login alone.

## Why

We want one form for every login. An app may have one for customers, one for staff and one for programs, each with
routes of its own.

## Consequences

- Routes beside a `Closed` with routes are open. A developer who wants a forgotten line to lock a route closes the whole
  app, by [ADR 0004](0004-a-route-is-closed-until-it-is-opened.md).
- An `Open` inside asks for the login of its `Closed`, so a role is one of that login.
- Several `Closed` for the whole app each let their callers in.
- An unknown path gets 404 beside a `Closed` with routes, and 401 in an app closed as a whole.
- ASP.NET leaves out a `FallbackPolicy` of the app on routes in a `Closed`.
- A `Closed` takes a `RouteGroup`, and stands in none.

## Rejected

- Routes in the constructor of each login: every login would close them by code of its own.
- An `AuthorizationPolicy` from each login: ASP.NET joins two so that both have to agree. A route with two logins needs
  one of them.
