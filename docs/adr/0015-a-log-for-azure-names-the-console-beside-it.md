# An app that logs to Azure lists the console separately

## Decision

`AzureTarget` from the package `AspDeck.Azure` only writes to Azure App Service. An app lists the console as a target of
its own:

```csharp
new Log(
    new ConsoleTarget(),
    new AzureTarget()
)
```

On Azure, an app waits two seconds when it stops.

## Why

The list shows where a log goes, by [ADR 0014](0014-a-log-goes-to-named-targets.md). If a target also wrote to the
console, you would not see that in the list.

If an app fails, its last lines say why, and they could get lost. The logger of Microsoft writes once a second and drops
the waiting lines when the app stops.

## Consequences

- An app that only has an `AzureTarget` does not start on your own machine, because it writes nothing there.
- Such an app does not start on Azure either while the file log is turned off. On Windows, Azure turns it off by itself
  after 12 hours.
- The log stream may show a line twice, from the console and from the file.
- An app on Azure stops two seconds later, even if the file log is turned off.
- If an app sets the `FlushPeriod` of Azure above two seconds, it loses its last lines in the file again.

## Rejected

- One target for the console and Azure: its name would leave one of them out, or a reader would miss one.
- Our own logger for the files: it would copy the one of Microsoft because of one missing line.
