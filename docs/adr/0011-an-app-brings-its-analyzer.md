# An app brings its analyzer

## Decision

The package `AspDeck` carries an analyzer. `DECK1001_UnfillableRecord` warns of a `Get` or a `Delete` that takes a
record ASP.NET could fill from a body alone, or a `JsonBody`:

```csharp
new Get("/orders", (NewOrder order) => order.Item)
new Get("/orders").Taking(new JsonBody<NewOrder>())
```

[`DECK1002_DroppedTask`](0052-work-is-waited-for-or-stops-the-build.md) stops a build that drops a `Task`.

An app raises one in `.editorconfig`: `dotnet_diagnostic.DECK1001_UnfillableRecord.severity = error`.

## Why

We want to see the mistake as we type. By [ADR 0002](0002-an-app-put-together-wrong-does-not-start.md) the app does not
start with it.

We want every app to have the rules, and nobody installs a package they do not know.

## Consequences

- `User` passes, and a record with an attribute such as `[FromBody]`, a `TryParse` or a `BindAsync`.
- A class or an interface passes, for it may be a service. A record as a service gets the warning.
- A function in a variable, a condition or an `AsHttpAnswer` passes until the start.
- A `JsonBody` made outside its route, or in an `HttpMethodRoute`, passes until the start.

The analyzer stays on a version of Roslyn that every SDK of .NET 10 can load.

## Rejected

- A signature that takes parsable values alone: each route would spell its types, and a `User` or a service would have
  no place.
- A package of its own: an app without it sees no warning.
- An error for `DECK1001_UnfillableRecord`: a record as a service would stop a working build.
- A warning of a rule that nothing checks: [an app checks every rule](0055-an-app-checks-every-rule.md).
