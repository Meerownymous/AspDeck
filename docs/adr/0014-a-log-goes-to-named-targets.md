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

A log never falls silent unnoticed. An app without a target that writes does not start. An app that
does not start logs the reason, and prints it to the error output if the log fails too.

## Why

We do not want to search for lost lines. They say why an app fails.

## Consequences

- A package adds a target as an `IFeature<ILoggingBuilder>`. One that cannot work where the app runs has to say so.
  For Azure see [ADR 0015](0015-a-log-for-azure-names-the-console-beside-it.md).
- Without a `Log` the targets of ASP.NET stay.
- With a `LogLevel` of `None` the app starts and prints a warning.
- Two `Log` keep an app from starting, and the targets of both have the reason.
- `ProviderTarget` takes a function, so the app disposes the provider and its last lines arrive.
- A provider added by hand stays. One of ASP.NET, such as its console, goes if it stands ahead of the `Log`.
- If one ingredient fails, the others still add their services.
- A setting read ahead of the app, or a builder that fails, shows in the exception alone.

## Rejected

- Targets on top of those of ASP.NET: an app could not leave out the console.
- An `ILogger` as a target, as in 0.6.0: the lines of ASP.NET never reach it.
- An interface for targets: `InDevelopment` would be written twice.
