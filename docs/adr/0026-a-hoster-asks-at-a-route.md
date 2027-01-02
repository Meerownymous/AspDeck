# A hoster asks at a route

## Decision

A `HealthAnswer` is the answer of a route, so its path stands in the list of routes. It returns 200, or 503 while a check
fails:

```csharp
new Get("/health", new HealthAnswer())
    .Unredirected()
    .Unlimited(),
new Get("/health/database",
    new HealthAnswer(
        new NamedCheck("database", database.Answers)
    )
)
```

The place of the route decides who gets in, as for any route:

| The app has | What opens the route to the hoster |
| --- | --- |
| a `Closed` | the route stands outside of it |
| a fallback policy of ASP.NET | an `Open` with `EveryoneAccess` |
| `Https`, and the hoster asks over HTTP | `.Unredirected()` |
| a `RequestLimit` | `.Unlimited()` |

A check fails if it throws or takes longer than three seconds. Requests at the same time share one run. A check that
hangs doesn't start again until it ends.

## Why

You see in the app which paths it answers, and who may call them.

## Consequences

- Without `.Unredirected()`, a hoster over HTTP gets a 307. Some count that as healthy.
- `.Unredirected()` needs a path without parameters.
- Middleware at `BeforeFiles` can answer before the route.
- If the hoster restarts on 503, only add checks that a restart can fix.
- The log names the failed check, and the answer doesn't.
- `AddHealthChecks` adds a check to every `HealthAnswer`.

## Rejected

- An ingredient with a path of its own: nobody sees the path in the app.
- A `HealthAnswer` that opens its route by itself: a `Closed` around it would lie.
- Our own `IHealthCheck`: checks from NuGet would need a wrapper.
