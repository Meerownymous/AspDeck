# A log goes to named targets

## Decision

`Log` takes the targets of a log as features, by [ADR 0012](0012-a-feature-changes-an-ingredient.md). They replace the
targets of ASP.NET:

```csharp
new Log(
    new ConsoleTarget(),
    new ProviderTarget(() => new DebugLoggerProvider())
        .InDevelopment()
)
```

If an ingredient throws at its place, the app logs the exception as critical and then throws it.

## Why

We want to see in the list of an app where its log goes. We do not want to search for the reason if an app fails to start
on a server.

## Consequences

- A package adds a target as an `IFeature<ILoggingBuilder>`, and `InProduction()` works on it.
- An app without a `Log` keeps the targets of ASP.NET.
- Two `Log` keep an app from starting, by [ADR 0002](0002-an-app-put-together-wrong-does-not-start.md).
- `ProviderTarget` takes a function, so the app disposes the provider and its last lines arrive.
- A `Log` drops a provider that the builder or an ingredient ahead of it added by hand, and one added behind it stays.
  In a `ProviderTarget` it works in every order.
- An app whose `Log` has no target in its environment logs nothing.
- An exception ahead of the built app, such as one for a missing setting, reaches no log.

## Rejected

- Targets on top of those of ASP.NET: an app could not leave out the console.
- An `ILogger` as a target, as in 0.6.0: the lines of ASP.NET never reach it.
- An interface for targets: `InDevelopment` would be written once more for it.
