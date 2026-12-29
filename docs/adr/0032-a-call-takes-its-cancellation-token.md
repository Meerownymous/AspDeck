# A call takes its cancellation token

## Decision

A `CancellationToken` belongs to one call of a method. It is the last parameter, `cancel`, and always optional:

```csharp
Task<string[]> Roles(User user, CancellationToken cancel = default);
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

- An `IRoleSource`, an `IAccess` and an `IHealthCheck` take the token. One of an app that lacks the parameter no longer
  compiles.
- A decorator hands the token on. The compiler does not tell if it forgets.
- If the browser goes away, an `OperationCanceledException` ends the request. The route stays closed, and the log has no
  error.
- A source that throws another exception as it is stopped leaves an error in the log.
- `ILoginKeys` has no token, for ASP.NET reads and stores keys without one.
- `IRequestRule` has none either, for its `HttpContext` brings it along.

## Rejected

- The token in the constructor: the object lives as long as the app, and a token ends with one request.
- A token that has to be named: each caller without one would write `CancellationToken.None`.
- The `HttpContext` for an access or a role source: a test would have to build a request.
