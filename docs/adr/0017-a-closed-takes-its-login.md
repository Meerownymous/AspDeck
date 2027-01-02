# A Closed takes the login for its routes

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

## Why

An app may have one login for customers, one for staff and one for programs, each with its own routes. A part such as
`/admin` needs its own secret.

## Consequences

- An `IRoute` has a second method, `Configure`, for the services a login adds.
- A `Closed` only lets in callers of its own login. This also holds for an `[Authorize]` or an `Open` that needs a
  login.
- The login of a `Closed` and its schemes are never the default of the app. A sign-in must name its scheme.
- An app doesn't start if a `Closed` is inside another, or if ASP.NET would open a route inside it.
- If ASP.NET skips the check of a caller, a closed route answers 500.
- The routes [of an `OpenIdLogin`](../logins.md#log-in-at-a-provider) are outside each `Closed`.
- An unknown path gets 404 or [a page](../frontend.md#answer-unknown-paths-with-the-page).

## Rejected

- A `Closed` for the whole app next to the routes: they would no longer show what is closed.
- An `AuthorizationPolicy` from each login: ASP.NET joins two so that both have to agree. A route with two logins only
  needs one.
- A second `Closed` inside the first: a request has room for only one client id and secret.
