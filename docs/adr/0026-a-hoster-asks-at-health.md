# A hoster asks at /health

## Decision

`Health` answers a `GET` or `HEAD` of `/health` with 200, or with 503 while a check fails:

```csharp
new Health("database", cancel => database.Answers(cancel))
```

It acts at the place `Health`, ahead of `Https`, files, routes and the login. ASP.NET runs the checks side by side. One
that throws or takes longer than three seconds fails.

## Why

We want a hoster to restart an app that hangs. A hoster often asks over HTTP by IP address. A redirect would lead it to
an address without a certificate.

## Consequences

- An app that hangs gives no answer, also without a check.
- If the hoster restarts on 503, a database that is down takes the app along. Such an app names only checks that a
  restart mends.
- The answer names no check. The log does, with the reason.
- Middleware of the app does not see the request.
- ASP.NET checks `AllowedHosts` first, and answers 400 to an IP address it does not name.
- Everyone can ask, and each request runs each check. One that ignores its signal goes on behind the answer.
- With a route at `/health` or two checks of one name, no app
  [starts](0002-an-app-put-together-wrong-does-not-start.md).
- A check added by `AddHealthChecks` counts too. Its `Degraded` gets 200.

## Rejected

- A route: a `Closed`, a fallback policy or `Https` would stop the hoster.
- `IHealthCheck` of ASP.NET for our checks: it asks for a result and a context.
- A second path for readiness: a route of the app can answer it.
