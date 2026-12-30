# A hoster asks at /health

## Decision

`Health` answers a `GET` or `HEAD` of its path with 200, or with 503 while a check fails. The path is `/health`, unless
you name another one:

```csharp
new Health(),
new Health("/ready")
    .Check("database", database.Answers)
    .Check("redis", new RedisHealthCheck("localhost"))
    .Within(TimeSpan.FromSeconds(5))
```

It runs at the place `Health`, before `Https`, files, routes and the login. All checks run in parallel. A check fails if
it throws or takes longer than three seconds.

Requests at the same time share one run, even if one caller leaves. A check that hangs doesn't start again until it
ends.

## Why

A hoster should only restart an app if a restart helps. Hosters often ask over HTTP by IP address. A redirect would send
them to an address without a certificate.

## Consequences

- If the hoster restarts on 503, a database that is down takes the app down too. Such a path must only have checks that
  a restart can fix.
- The answer doesn't say which check failed. The log does.
- ASP.NET checks `AllowedHosts` first, and returns 400 for an IP address that isn't in it.
- The app [doesn't start](0002-an-app-put-together-wrong-does-not-start.md) if a route or a second `Health` has its
  path, or if two checks of a `Health` share a name.
- A check added by `AddHealthChecks` counts at every path. Its `Degraded` gets 200.
- An `IHealthCheckPublisher` only sees those checks.

## Rejected

- A route: a `Closed`, a fallback policy or `Https` would stop the hoster.
- Our own `IHealthCheck`: checks from NuGet would need a wrapper.
- A run for each request: anyone could keep the database busy.
