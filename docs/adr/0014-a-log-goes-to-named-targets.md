# An app lists the targets of its log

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

A log never goes silent unnoticed. If an app has no target that writes, it doesn't start. An app that doesn't start logs
the reason, or prints it to the error output if the log fails too.

## Why

If log lines got lost, nobody would know why an app fails.

## Consequences

- A package adds a target as an `IFeature<ILoggingBuilder>`. If a target cannot work where the app runs, it has to say
  so. For Azure, see [ADR 0015](0015-a-log-for-azure-names-the-console-beside-it.md).
- Without a `Log`, the targets of ASP.NET stay.
- With a `LogLevel` of `None`, the app starts and prints a warning.
- An app with two `Log` doesn't start, and the targets of both get the reason.
- `ProviderTarget` takes a function, so the app disposes the provider and its last lines arrive.
- A provider added by hand stays. One of ASP.NET, such as its console, is removed if you add it before the `Log`.
- If one ingredient fails, the others still add their services.
- If a builder fails, or a setting that you read before the app, only the exception shows it.

## Rejected

- Targets in addition to those of ASP.NET: an app couldn't leave out the console.
- An `ILogger` as a target, as in 0.6.0: the lines of ASP.NET never reach it.
- An interface for targets: we would write `InDevelopment` twice.
