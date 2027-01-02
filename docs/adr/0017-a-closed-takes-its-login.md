# A Closed takes the login for its routes

It replaces [ADR 0016](0016-a-basic-auth-may-stand-around-routes.md).

## Decision

`Closed` is a route that closes the routes inside it. It takes an `ILogin` that says how a caller gets in. An `Open`
inside it decides by itself who may use its routes:

```csharp
new Routes(
    new Get("/products", () => …),
    new Closed(
        new BasicAuthLogin(settings.Section("Login")),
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

An app has one `Routes`, and it shows the closed routes.

## Why

An app may have one login for customers, one for staff and one for programs, each with its own routes.

## Consequences

- An `IRoute` has a second method, `Configure`, for the services a login adds.
- A `Closed` only lets in callers of its own login. This also holds for an `[Authorize]` or an `Open` that needs a
  login.
- The login of a `Closed` and its schemes are never the default of the app. A sign-in must name its scheme.
- An app doesn't start if a `Closed` is inside another, or if ASP.NET would open a route inside it.
- If ASP.NET skips the check of a caller, a closed route answers 500.
- The routes [of an `OpenIdLogin`](0019-an-app-writes-the-routes-of-a-login.md) are outside each `Closed`.
- An unknown path gets 404 or [a page](0023-an-unknown-path-gets-the-page.md).
- A test calls each nesting of AspDeck's routes, and fails if it lacks a new route or login.

## Rejected

- A `Closed` for the whole app next to the routes: they would no longer show what is closed.
- An `AuthorizationPolicy` from each login: ASP.NET joins two so that both have to agree. A route with two logins
  only needs one.
