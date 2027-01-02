# Each call takes its own cancellation token

## Decision

A `CancellationToken` belongs to one call of a method. It is the last parameter, is called `cancel`, and is always
optional:

```csharp
Task<bool> Allows(ClaimsPrincipal caller, CancellationToken cancel = default);
```

A function has a form with the token and one without:

```csharp
new Roles(user => team.Roles(user.Id))
new Roles((user, cancel) => team.Roles(user.Id, cancel))
```

During a request, the token is the `RequestAborted` of ASP.NET.

## Why

If the browser has gone away, the database would go on reading for nobody. An app that doesn't need the token doesn't
see it.

## Consequences

- An `IAccess` takes the token. If an app has written one without the parameter, it no longer compiles.
- For a health check, the token says that its time is over, because [several requests](0026-a-hoster-asks-at-a-route.md)
  wait for it.
- A decorator has to pass the token on. The compiler doesn't tell you if you forget it.
- If the browser goes away, an `OperationCanceledException` ends the request. The route stays closed, and the log has no
  error.
- If a function throws another exception when it is stopped, the log has an error.
- The keys of a login have no token, because ASP.NET reads and stores them without one.
- The functions of `AllowedRequests` and [`Intercepted`](0043-middleware-may-stand-around-routes.md) don't have one
  either, because it is already in their `HttpContext`.

## Rejected

- The token in the constructor: the object lives as long as the app, and a token ends with one request.
- A required token: every caller without one would have to write `CancellationToken.None`.
- The `HttpContext` for an access or the roles: a test would have to build a request.
