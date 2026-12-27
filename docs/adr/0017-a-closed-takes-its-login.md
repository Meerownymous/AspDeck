# A Closed takes its login

It replaces [ADR 0016](0016-a-basic-auth-may-stand-around-routes.md).

## Decision

`Closed` is a route that closes the routes inside. The `ILogin` it takes says how a caller gets in, and an `Open` inside
decides by itself who may use its routes:

```csharp
new Routes(
    new Get("/products", () => …),
    new Closed(
        new BasicAuth(settings.Section("Login")),
        new RouteGroup("/orders",
            new Get("/", () => …),
            new Open(
                new EveryoneAccess(),
                new Get("/help", () => …)
            )
        )
    )
)
```

An app has one `Routes`, and it shows which routes are closed.

## Why

An app may have a login for customers, one for staff and one for programs, each with routes of its own.

## Consequences

- An `IRoute` has a second method, `Configure`, for the services a login adds.
- A `Closed` lets in callers of its own login alone, also through an `Open` or an `[Authorize]` inside.
- A route outside gives a login of a `Closed` no weight, even if ASP.NET made it the default.
- An app does not start with a `Closed` inside another one, or with an `[AllowAnonymous]` inside a `Closed`.
- An unknown path gets 404.
- ASP.NET leaves out a `FallbackPolicy` of the app on routes in a `Closed`.
- A test asks each nesting of the routes AspDeck has, and fails for a new route or login it lacks.

## Rejected

- A `Closed` for the whole app beside the routes: the list of routes no longer shows what is closed.
- An `AuthorizationPolicy` from each login: ASP.NET joins two so that both have to agree. A route with two logins needs
  one of them.
