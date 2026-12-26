# A log for Azure goes to the console too

## Decision

`ConsoleAndAzureTarget` of the package `AspDeck.Azure` writes to the console and to Azure App Service. On Azure an app waits two
seconds as it stops.

## Why

We want an app for Azure to start at our own desk too. Alone, the logger of Microsoft writes nothing there. By
[ADR 0014](0014-a-log-goes-to-named-targets.md) an app without a target that writes does not start.

We do not want an app to stay down if it restarts while the file log is turned off. Azure turns it off by itself after
12 hours on Windows.

We do not want to lose the lines that say why an app fails. The logger of Microsoft writes once a second and drops what
waits as the app stops.

## Consequences

- The log stream may show a line twice, from the console and from the file.
- An app on Azure stops two seconds later, with the file log turned off too.
- An app that sets the `FlushPeriod` of Azure above two seconds loses its last lines in the file again.
- `AppServiceTarget` writes to Azure alone, for an app with other targets beside it. Elsewhere it stays silent.

## Rejected

- A `ConsoleTarget` that each app adds by itself: an app that forgets it fails at its first restart.
- A logger of our own for the files: it would copy the one of Microsoft for one missing line.
