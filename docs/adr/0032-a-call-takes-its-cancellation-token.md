# A call takes its cancellation token

## Decision

A `CancellationToken` belongs to one call of a method. It is the last parameter, `cancel`, and always optional:

```csharp
Task<bool> Allows(ClaimsPrincipal caller, CancellationToken cancel = default);
```

A function has a form with the token and one without:

```csharp
new Roles(user => team.Roles(user.Id))
new Roles((user, cancel) => team.Roles(user.Id, cancel))
```

During a request the token is the `RequestAborted` of ASP.NET.

## Why

We do not want the database to go on reading for a browser that has gone away. An app without a use for the token does
not see it.

## Consequences

- An `IAccess` takes the token. One of an app that lacks the parameter no longer compiles.
- A health check gets the signal that its time is over, for [several requests](0026-a-hoster-asks-at-health.md) wait for it.
- A decorator hands the token on. The compiler does not tell if it forgets.
- If the browser goes away, an `OperationCanceledException` ends the request. The route stays closed, and the log has no
  error.
- A function that throws another exception as it is stopped leaves an error in the log.
- The keys of a login have no token, for ASP.NET reads and stores them without one.
- The functions of `AllowedRequests` and [`MiddlewareRoute`](0043-middleware-may-stand-around-routes.md) have none either,
  for their `HttpContext` brings it along.

## Rejected

- The token in the constructor: the object lives as long as the app, and a token ends with one request.
- A token that has to be named: each caller without one would write `CancellationToken.None`.
- The `HttpContext` for an access or the roles: a test would have to build a request.
