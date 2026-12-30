# An app warns at the start if something looks wrong

## Decision

If an ingredient sees something odd at the start, it says so in a `StartWarning`. The app logs each warning once, as
soon as it listens. With a `StopAtWarnings`, the app doesn't start if there is a warning:

```csharp
new WebApp(
    new StopAtWarnings(),
    new Https(),
    new Routes(…)
)
```

So far there are two warnings:

- `Https` [knows no port](0024-a-request-over-http-goes-to-https.md), and the app has neither a `ReverseProxy` nor an
  `UncheckedReverseProxy`.
- `ASPNETCORE_FORWARDEDHEADERS_ENABLED` is on, and the app also has [one of these two](0025-an-app-names-its-proxy.md).

## Why

[A sure mistake](0002-an-app-put-together-wrong-does-not-start.md) stops every app. A likely mistake may turn out to be
fine, because the hoster may have set the variable, for example. We still want to hear about it before the first visitor
comes.

## Consequences

- The log and `StopAtWarnings` read the same list, so a new warning reaches both.
- ASP.NET only knows all addresses of an app once it listens. So `StopAtWarnings` stops the app a moment later, before
  its first `Cycle` runs.
- The exception names every warning.
- An app may have its own `StartWarning`.
- The warning that the [log is turned off](0014-a-log-goes-to-named-targets.md) goes to the error output, and
  `StopAtWarnings` ignores it.

## Rejected

- The app never starts in these two cases: an app that is right would need a way around it.
- A warning at the first request over HTTP: it may come days later.
- An interface for warnings: a text and a function are enough.
