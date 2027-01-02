# A hoster asks at a route

## Decision

`/health` is an ordinary route. AspDeck has no class of its own for it:

```csharp
new Get("/health")
    .Taking()
    .Responding(database.State, new Ok200(), new Unavailable503())
    .Unredirected()
    .Unlimited()
```

The route says by itself who gets in:

| The app has | What opens the route to the hoster |
| --- | --- |
| a `Closed` | the route stands outside of it |
| a fallback policy of ASP.NET | an `Open` with `EveryoneAccess` |
| `Https`, and the hoster asks over HTTP | `.Unredirected()` |
| a `RequestLimit` | `.Unlimited()` |

An app that wants the checks of ASP.NET puts `MapHealthChecks` into an `AsRoute`.

## Why

You see in the app which paths it answers, and who may call them. AspDeck already has what such a route needs.

## Consequences

- Without `.Unredirected()`, a hoster over HTTP gets a 307. Some hosters count that as healthy.
- `.Unredirected()` needs a path without parameters.
- Each request runs the check, so a stranger can keep it busy.
- A description of the API shows the route.
- ASP.NET checks `AllowedHosts` first, and returns 400 for an IP address that isn't in it.

## Rejected

- An ingredient with a path of its own: nobody sees the path in the app.
- An answer of its own, with named checks: ASP.NET already has health checks, and a method does the same.
- `/health` open over HTTP by default: the app wouldn't show it.
