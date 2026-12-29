# A Closed takes its login

It replaces [ADR 0016](0016-a-basic-auth-may-stand-around-routes.md).

## Decision

`Closed` is a route that closes the routes inside. The `ILogin` it takes says how a caller gets in, and an `Open` inside
decides by itself who may use its routes:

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

An app has one `Routes`, and it shows which routes are closed.

## Why

An app may have a login for customers, one for staff and one for programs, each with its own routes.

## Consequences

- An `IRoute` has a second method, `Configure`, for the services a login adds.
- A `Closed` lets in callers of its own login alone, also through an `[Authorize]` or an `Open` that needs a login.
- A login of a `Closed` is no default of the app, with each scheme it adds. A sign-in names its scheme.
- An app does not start with a `Closed` inside another one, or with a route inside that ASP.NET would open.
- If ASP.NET skips the check of a caller, a closed route answers 500.
- The routes of a login stand at the root, outside each group and `Open`.
- An unknown path gets 404 or [a page](0023-an-unknown-path-gets-the-page.md).
- A test asks each nesting of the routes AspDeck has, and fails for a new route or login it lacks.

## Rejected

- A `Closed` for the whole app beside the routes: the routes no longer show what is closed.
- An `AuthorizationPolicy` from each login: ASP.NET joins two so that both have to agree. A route with two logins needs
  one of them.
