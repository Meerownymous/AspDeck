# A hoster asks at /health

## Decision

`Health` answers a `GET` or `HEAD` of its path with 200, or with 503 while a check fails. Without a path of its
own it is `/health`:

```csharp
new Health(),
new Health("/ready")
    .Check("database", database.Answers)
    .Check("redis", new RedisHealthCheck("localhost"))
    .Within(TimeSpan.FromSeconds(5))
```

It acts at the place `Health`, ahead of `Https`, files, routes and the login. The checks run side by side. One that throws
or takes longer than three seconds fails.

Requests at the same time share one run, also if one caller leaves. A check that hangs does not start again until it ends.

## Why

We want a hoster to restart an app only if a restart helps. A hoster often asks over HTTP by IP address. A redirect would
lead it to an address without a certificate.

## Consequences

- If the hoster restarts on 503, a database that is down takes the app along. Such a path names only checks that a
  restart mends.
- The answer names no check. The log does.
- ASP.NET checks `AllowedHosts` first, and answers 400 to an IP address it does not name.
- With a route at the path, two `Health` at one path or two checks of one name in a `Health`, no app
  [starts](0002-an-app-put-together-wrong-does-not-start.md).
- A check added by `AddHealthChecks` counts at each path. Its `Degraded` gets 200.
- An `IHealthCheckPublisher` sees those alone.

## Rejected

- A route: a `Closed`, a fallback policy or `Https` would stop the hoster.
- An `IHealthCheck` of our own: checks from NuGet would need a wrapper.
- A run for each request: anyone could keep the database busy.
