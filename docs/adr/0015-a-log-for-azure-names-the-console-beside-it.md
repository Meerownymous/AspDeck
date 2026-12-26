# A log for Azure names the console beside it

## Decision

`AzureTarget` of the package `AspDeck.Azure` writes to Azure App Service alone. An app names the console beside it:

```csharp
new Log(
    new ConsoleTarget(),
    new AzureTarget()
)
```

On Azure an app waits two seconds as it stops.

## Why

We want to read in the list where a log goes, by [ADR 0014](0014-a-log-goes-to-named-targets.md). A target that brings
the console along would hide it.

We do not want to lose the lines that say why an app fails. The logger of Microsoft writes once a second and drops what
waits as the app stops.

## Consequences

- An app with an `AzureTarget` alone does not start at our own desk, for it writes nothing there.
- Such an app does not start on Azure either while the file log is turned off. Azure turns it off by itself after 12
  hours on Windows.
- The log stream may show a line twice, from the console and from the file.
- An app on Azure stops two seconds later, with the file log turned off too.
- An app that sets the `FlushPeriod` of Azure above two seconds loses its last lines in the file again.

## Rejected

- A target for the console and Azure in one: its name or its reader would miss one of them.
- A logger of our own for the files: it would copy the one of Microsoft for one missing line.
