# A start tells what looks wrong

## Decision

An ingredient that sees something odd at the start names it in a `StartWarning`. The app logs each warning once, as soon
as it listens. A `StopAtWarnings` turns them into an app that does not start:

```csharp
new WebApp(
    new StopAtWarnings(),
    new Https(),
    new Routes(…)
)
```

Two cases warn so far:

- `Https` [knows no port](0024-a-request-over-http-goes-to-https.md), and the app has neither a `ReverseProxy` nor an `UncheckedReverseProxy`.
- `ASPNETCORE_FORWARDEDHEADERS_ENABLED` is on beside [one of the two](0025-an-app-names-its-proxy.md).

## Why

[A sure mistake](0002-an-app-put-together-wrong-does-not-start.md) stops every app. We want to see a likely one ahead of
the first visitor. Such an app may still be right, for its hoster may have set the variable.

## Consequences

- The log and `StopAtWarnings` read the same list, so a new warning reaches both.
- ASP.NET knows all addresses of an app only once it listens. A `StopAtWarnings` therefore stops it a moment later, ahead
  of its first `Cycle`.
- The exception names every warning.
- An app may have a `StartWarning` of its own.
- The [log that is turned off](0014-a-log-goes-to-named-targets.md) warns at the error output, and `StopAtWarnings` lets it pass.

## Rejected

- No start in both cases: an app that is right would need a way out.
- A warning at the first request over HTTP: it may come days later.
- An interface for warnings: a text and a function say it all.
